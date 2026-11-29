using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClaimsHub.Api.Claims;

public static class ClaimEvents
{
    public const string StatusChangedTopic = "claim-status-changed";

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}

// One event per saved status change. It never holds the reserve: the reserve is internal.
public record ClaimStatusChangedEvent(
    int StatusHistoryId,
    int ClaimId,
    int ClaimantId,
    int ChangedByUserId,
    ClaimStatus? FromStatus,
    ClaimStatus ToStatus,
    DateTime ChangedAt,
    decimal? SettlementAmount,
    string Currency,
    string? RejectionReason);
