using System.ComponentModel.DataAnnotations;
using ClaimsHub.Api.Policies;
using ClaimsHub.Api.Users;

namespace ClaimsHub.Api.Claims;

// Each method checks every rule first and changes the claim only after all checks pass.
public class Claim
{
    private Claim() { }

    public int Id { get; private set; }
    public int PolicyId { get; private set; }
    public Policy Policy { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public DateOnly IncidentDate { get; private set; }
    public ClaimStatus Status { get; private set; }
    public int? AssignedOfficerId { get; private set; }
    public decimal ReserveAmount { get; private set; }
    public decimal? SettlementAmount { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime SubmittedAt { get; private set; }

    // Maps to the PostgreSQL xmin system column (Npgsql concurrency token).
    [Timestamp]
    public uint Version { get; private set; }

    public List<ClaimStatusHistory> StatusHistory { get; private set; } = [];
    public List<InformationRequest> InformationRequests { get; private set; } = [];

    public static Claim Submit(Policy policy, User claimant, string description, DateOnly incidentDate, DateTime nowUtc)
    {
        if (claimant.Role != UserRole.Claimant)
            throw new ClaimRuleException(RuleError.Forbidden, "Only claimants can submit claims.");
        if (policy.ClaimantId != claimant.Id)
            throw new ClaimRuleException(RuleError.NotFound, "Policy not found.");
        if (string.IsNullOrWhiteSpace(description))
            throw new ClaimRuleException(RuleError.BadInput, "Description is required.");
        // +1 day lets users ahead of UTC (for example UTC+8) enter their local today.
        if (incidentDate > DateOnly.FromDateTime(nowUtc).AddDays(1))
            throw new ClaimRuleException(RuleError.BadInput, "Incident date cannot be in the future.");

        var claim = new Claim
        {
            Policy = policy,
            PolicyId = policy.Id,
            Description = description,
            IncidentDate = incidentDate,
            Status = ClaimStatus.Submitted,
            SubmittedAt = nowUtc,
        };
        claim.StatusHistory.Add(new ClaimStatusHistory(null, ClaimStatus.Submitted, claimant.Id, nowUtc));
        return claim;
    }

    public void PickUp(User officer, DateTime nowUtc)
    {
        if (officer.Role != UserRole.Officer)
            throw new ClaimRuleException(RuleError.Forbidden, "Only officers can pick up claims.");
        EnsureOpen();
        if (AssignedOfficerId is not null)
            throw new ClaimRuleException(RuleError.Conflict, "Claim is already assigned.");

        AssignedOfficerId = officer.Id;
        ChangeStatus(ClaimStatus.UnderReview, officer.Id, nowUtc);
    }

    public void SetReserve(User officer, decimal amount)
    {
        EnsureAssignedOfficer(officer);
        EnsureOpen();
        if (amount < 0)
            throw new ClaimRuleException(RuleError.BadInput, "Reserve cannot be negative.");

        ReserveAmount = amount;
    }

    public void AskQuestion(User officer, string question, DateTime nowUtc)
    {
        EnsureAssignedOfficer(officer);
        EnsureStatus(ClaimStatus.UnderReview);
        if (string.IsNullOrWhiteSpace(question))
            throw new ClaimRuleException(RuleError.BadInput, "Question is required.");

        InformationRequests.Add(new InformationRequest(question, officer.Id, nowUtc));
        ChangeStatus(ClaimStatus.AwaitingInfo, officer.Id, nowUtc);
    }

    public void AnswerQuestion(User claimant, string answer, DateTime nowUtc)
    {
        if (claimant.Role != UserRole.Claimant)
            throw new ClaimRuleException(RuleError.Forbidden, "Only claimants can answer questions.");
        if (Policy.ClaimantId != claimant.Id)
            throw new ClaimRuleException(RuleError.NotFound, "Claim not found.");
        EnsureStatus(ClaimStatus.AwaitingInfo);
        if (string.IsNullOrWhiteSpace(answer))
            throw new ClaimRuleException(RuleError.BadInput, "Answer is required.");

        // AwaitingInfo always has exactly one open request: AskQuestion is the only way in.
        InformationRequests.Single(r => r.Answer is null).SetAnswer(answer, nowUtc);
        ChangeStatus(ClaimStatus.UnderReview, claimant.Id, nowUtc);
    }

    public void Settle(User officer, decimal amount, DateTime nowUtc)
    {
        EnsureAssignedOfficer(officer);
        EnsureStatus(ClaimStatus.UnderReview);
        if (amount <= 0)
            throw new ClaimRuleException(RuleError.BadInput, "Settlement amount must be greater than 0.");
        if (amount > Policy.CoverageLimit)
            throw new ClaimRuleException(RuleError.BadInput, "Settlement amount is above the policy coverage limit.");

        SettlementAmount = amount;
        ChangeStatus(ClaimStatus.Settled, officer.Id, nowUtc);
    }

    public void Reject(User officer, string reason, DateTime nowUtc)
    {
        EnsureAssignedOfficer(officer);
        EnsureStatus(ClaimStatus.UnderReview);
        if (string.IsNullOrWhiteSpace(reason))
            throw new ClaimRuleException(RuleError.BadInput, "Rejection reason is required.");

        RejectionReason = reason;
        ChangeStatus(ClaimStatus.Rejected, officer.Id, nowUtc);
    }

    private void EnsureAssignedOfficer(User officer)
    {
        if (officer.Role != UserRole.Officer || AssignedOfficerId != officer.Id)
            throw new ClaimRuleException(RuleError.Forbidden, "Only the assigned officer can do this.");
    }

    private void EnsureOpen()
    {
        if (Status is ClaimStatus.Settled or ClaimStatus.Rejected)
            throw new ClaimRuleException(RuleError.Conflict, "Claim is closed.");
    }

    private void EnsureStatus(ClaimStatus required)
    {
        EnsureOpen();
        if (Status != required)
            throw new ClaimRuleException(RuleError.Conflict, $"Claim must be {required}, but it is {Status}.");
    }

    private void ChangeStatus(ClaimStatus to, int changedByUserId, DateTime nowUtc)
    {
        StatusHistory.Add(new ClaimStatusHistory(Status, to, changedByUserId, nowUtc));
        Status = to;
    }
}
