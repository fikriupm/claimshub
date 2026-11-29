using System.Text.Json;
using Confluent.Kafka;

namespace ClaimsHub.Api.Claims;

// Call only after SaveChangesAsync succeeded, so no event exists for a change that was not saved.
// Produce() does not wait for Kafka: a Kafka outage never blocks or fails a claim action.
public class ClaimEventPublisher(IProducer<string, string> producer, ILogger<ClaimEventPublisher> logger)
{
    public void PublishStatusChanges(Claim claim, IEnumerable<ClaimStatusHistory> savedChanges)
    {
        foreach (var change in savedChanges)
        {
            var statusChanged = new ClaimStatusChangedEvent(
                change.Id,
                claim.Id,
                claim.Policy.ClaimantId,
                change.ChangedByUserId,
                change.FromStatus,
                change.ToStatus,
                change.ChangedAt,
                claim.SettlementAmount,
                claim.Policy.Currency,
                claim.RejectionReason);

            // Key = claim ID: Kafka keeps the events of one claim in order.
            var message = new Message<string, string>
            {
                Key = claim.Id.ToString(),
                Value = JsonSerializer.Serialize(statusChanged, ClaimEvents.JsonOptions),
            };

            try
            {
                producer.Produce(ClaimEvents.StatusChangedTopic, message, report =>
                {
                    if (report.Error.IsError)
                        LogPublishFailure(change.Id, report.Error.Reason);
                });
            }
            catch (ProduceException<string, string> ex)
            {
                LogPublishFailure(change.Id, ex.Error.Reason);
            }
        }
    }

    private void LogPublishFailure(int statusHistoryId, string reason) =>
        logger.LogError("Could not publish status change {StatusHistoryId} to Kafka: {Reason}", statusHistoryId, reason);
}
