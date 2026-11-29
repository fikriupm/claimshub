using System.ComponentModel.DataAnnotations;
using ClaimsHub.Api.Policies;

namespace ClaimsHub.Api.Claims;

public record SubmitClaimRequest
{
    // Nullable so that [Required] can tell "missing" from 0 or a default date.
    [Required]
    public int? PolicyId { get; init; }

    [Required, MaxLength(2000)]
    public string? Description { get; init; }

    [Required]
    public DateOnly? IncidentDate { get; init; }
}

public record AmountRequest
{
    [Required, Money]
    public decimal? Amount { get; init; }
}

public record RejectClaimRequest
{
    [Required, MaxLength(2000)]
    public string? Reason { get; init; }
}

public record AskQuestionRequest
{
    [Required, MaxLength(2000)]
    public string? Question { get; init; }
}

public record AnswerQuestionRequest
{
    [Required, MaxLength(2000)]
    public string? Answer { get; init; }
}

public record ClaimSummaryResponse(
    int Id,
    string PolicyNumber,
    string Market,
    PolicyType Type,
    string Currency,
    ClaimStatus Status,
    DateOnly IncidentDate,
    DateTime SubmittedAt);

// ReserveAmount is null for claimants: the reserve is the insurer's internal estimate.
public record ClaimDetailResponse(
    int Id,
    int PolicyId,
    string PolicyNumber,
    string Market,
    PolicyType Type,
    string Currency,
    string Description,
    DateOnly IncidentDate,
    ClaimStatus Status,
    int? AssignedOfficerId,
    decimal? ReserveAmount,
    decimal? SettlementAmount,
    string? RejectionReason,
    DateTime SubmittedAt,
    List<StatusChangeResponse> Timeline,
    List<InformationRequestResponse> InformationRequests)
{
    public static ClaimDetailResponse From(Claim claim, bool showReserve) => new(
        claim.Id,
        claim.PolicyId,
        claim.Policy.PolicyNumber,
        claim.Policy.Market,
        claim.Policy.Type,
        claim.Policy.Currency,
        claim.Description,
        claim.IncidentDate,
        claim.Status,
        claim.AssignedOfficerId,
        showReserve ? claim.ReserveAmount : null,
        claim.SettlementAmount,
        claim.RejectionReason,
        claim.SubmittedAt,
        claim.StatusHistory
            .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id)
            .Select(h => new StatusChangeResponse(h.FromStatus, h.ToStatus, h.ChangedByUserId, h.ChangedAt))
            .ToList(),
        claim.InformationRequests
            .OrderBy(r => r.AskedAt).ThenBy(r => r.Id)
            .Select(r => new InformationRequestResponse(r.Id, r.Question, r.AskedAt, r.Answer, r.AnsweredAt))
            .ToList());
}

public record StatusChangeResponse(ClaimStatus? From, ClaimStatus To, int ChangedByUserId, DateTime ChangedAt);

public record InformationRequestResponse(int Id, string Question, DateTime AskedAt, string? Answer, DateTime? AnsweredAt);
