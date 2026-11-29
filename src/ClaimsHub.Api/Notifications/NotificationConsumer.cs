using System.Globalization;
using System.Text.Json;
using ClaimsHub.Api.Claims;
using ClaimsHub.Api.Data;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;

namespace ClaimsHub.Api.Notifications;

// The only writer of Notification rows. It reads claim status events from Kafka.
public class NotificationConsumer(
    IConfiguration configuration, IServiceScopeFactory scopeFactory, ILogger<NotificationConsumer> logger)
    : BackgroundService
{
    private const string ConsumerGroupId = "notifications";
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    // Consume() blocks its thread, so the loop runs on its own thread and does not hold up app startup.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => ConsumeLoopAsync(stoppingToken), stoppingToken);

    private async Task ConsumeLoopAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],
            GroupId = ConsumerGroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // Commit by hand, only after the Notification row is saved.
            EnableAutoCommit = false,
            AllowAutoCreateTopics = true,
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(ClaimEvents.StatusChangedTopic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
                await ConsumeOneAsync(consumer, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // The app is stopping.
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task ConsumeOneAsync(IConsumer<string, string> consumer, CancellationToken stoppingToken)
    {
        ConsumeResult<string, string> result;
        try
        {
            result = consumer.Consume(stoppingToken);
        }
        catch (ConsumeException ex)
        {
            logger.LogWarning("Kafka read failed: {Reason}", ex.Error.Reason);
            return;
        }

        try
        {
            var statusChanged = JsonSerializer.Deserialize<ClaimStatusChangedEvent>(result.Message.Value, ClaimEvents.JsonOptions)!;
            await SaveNotificationAsync(statusChanged, stoppingToken);
            consumer.Commit(result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Not saved or not committed: read the same event again after a short wait.
            // The unique StatusHistoryId stops a duplicate row.
            logger.LogError(ex, "Could not handle event at {Offset}. Retrying.", result.TopicPartitionOffset);
            consumer.Seek(result.TopicPartitionOffset);
            await Task.Delay(RetryDelay, stoppingToken);
        }
    }

    private async Task SaveNotificationAsync(ClaimStatusChangedEvent statusChanged, CancellationToken cancellationToken)
    {
        // The claimant already knows about changes they made (submit, answer).
        if (statusChanged.ChangedByUserId == statusChanged.ClaimantId)
            return;

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();

        // Kafka can deliver an event twice. Keep one notification per status change.
        if (await db.Notifications.AnyAsync(n => n.StatusHistoryId == statusChanged.StatusHistoryId, cancellationToken))
            return;

        db.Notifications.Add(new Notification
        {
            UserId = statusChanged.ClaimantId,
            ClaimId = statusChanged.ClaimId,
            StatusHistoryId = statusChanged.StatusHistoryId,
            Message = MessageFor(statusChanged),
            CreatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    // Never mention the reserve: it is the insurer's internal estimate.
    private static string MessageFor(ClaimStatusChangedEvent e) => e.ToStatus switch
    {
        ClaimStatus.UnderReview => $"Claim {e.ClaimId} is now under review.",
        ClaimStatus.AwaitingInfo => $"Claim {e.ClaimId}: the officer asked you a question. Open the claim to answer it.",
        ClaimStatus.Settled =>
            $"Claim {e.ClaimId} is settled for {e.SettlementAmount?.ToString("0.00", CultureInfo.InvariantCulture)} {e.Currency}.",
        ClaimStatus.Rejected => $"Claim {e.ClaimId} is rejected. Reason: {e.RejectionReason}",
        _ => $"Claim {e.ClaimId} status is now {e.ToStatus}.",
    };
}
