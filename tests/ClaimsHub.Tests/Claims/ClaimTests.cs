using ClaimsHub.Api.Claims;
using ClaimsHub.Api.Policies;
using ClaimsHub.Api.Users;

namespace ClaimsHub.Tests.Claims;

public class ClaimTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    private static readonly User Claimant = new() { Id = 1, Name = "Claimant 1", Role = UserRole.Claimant };
    private static readonly User OtherClaimant = new() { Id = 2, Name = "Claimant 2", Role = UserRole.Claimant };
    private static readonly User Officer = new() { Id = 3, Name = "Officer 1", Role = UserRole.Officer };
    private static readonly User OtherOfficer = new() { Id = 4, Name = "Officer 2", Role = UserRole.Officer };

    private static Policy NewPolicy() => new()
    {
        Id = 1,
        PolicyNumber = "MY-MOTOR-001",
        ClaimantId = Claimant.Id,
        Market = "MY",
        Currency = "MYR",
        Type = PolicyType.Motor,
        CoverageLimit = 50_000m,
    };

    private static Claim SubmittedClaim() =>
        Claim.Submit(NewPolicy(), Claimant, "Rear bumper damaged", Today, Now);

    private static Claim UnderReviewClaim()
    {
        var claim = SubmittedClaim();
        claim.PickUp(Officer, Now);
        return claim;
    }

    private static Claim AwaitingInfoClaim()
    {
        var claim = UnderReviewClaim();
        claim.AskQuestion(Officer, "Please send the police report number.", Now);
        return claim;
    }

    private static Claim SettledClaim()
    {
        var claim = UnderReviewClaim();
        claim.Settle(Officer, 1_000m, Now);
        return claim;
    }

    private static Claim RejectedClaim()
    {
        var claim = UnderReviewClaim();
        claim.Reject(Officer, "Damage happened before the policy start date.", Now);
        return claim;
    }

    private record Snapshot(
        ClaimStatus Status,
        int? AssignedOfficerId,
        decimal ReserveAmount,
        decimal? SettlementAmount,
        string? RejectionReason,
        int HistoryCount,
        int RequestCount,
        int OpenRequestCount);

    private static Snapshot Take(Claim claim) => new(
        claim.Status,
        claim.AssignedOfficerId,
        claim.ReserveAmount,
        claim.SettlementAmount,
        claim.RejectionReason,
        claim.StatusHistory.Count,
        claim.InformationRequests.Count,
        claim.InformationRequests.Count(r => r.Answer is null));

    // Proves the call fails with the expected error AND leaves the claim unchanged.
    private static void AssertRuleFails(Claim claim, RuleError expected, Action act)
    {
        var before = Take(claim);
        var ex = Assert.Throws<ClaimRuleException>(act);
        Assert.Equal(expected, ex.Error);
        Assert.Equal(before, Take(claim));
    }

    // ---------- Submit ----------

    [Fact]
    public void Submit_ValidInput_CreatesSubmittedClaimWithOneHistoryRow()
    {
        var claim = SubmittedClaim();

        Assert.Equal(ClaimStatus.Submitted, claim.Status);
        Assert.Null(claim.AssignedOfficerId);
        Assert.Equal(0m, claim.ReserveAmount);
        Assert.Equal(Now, claim.SubmittedAt);
        var row = Assert.Single(claim.StatusHistory);
        Assert.Null(row.FromStatus);
        Assert.Equal(ClaimStatus.Submitted, row.ToStatus);
        Assert.Equal(Claimant.Id, row.ChangedByUserId);
    }

    [Fact]
    public void Submit_IncidentDateUtcTodayPlusOne_IsAllowed()
    {
        var claim = Claim.Submit(NewPolicy(), Claimant, "Flood in kitchen", Today.AddDays(1), Now);

        Assert.Equal(Today.AddDays(1), claim.IncidentDate);
    }

    [Fact]
    public void Submit_IncidentDateUtcTodayPlusTwo_ThrowsBadInput()
    {
        var ex = Assert.Throws<ClaimRuleException>(() =>
            Claim.Submit(NewPolicy(), Claimant, "Flood in kitchen", Today.AddDays(2), Now));

        Assert.Equal(RuleError.BadInput, ex.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Submit_EmptyDescription_ThrowsBadInput(string description)
    {
        var ex = Assert.Throws<ClaimRuleException>(() =>
            Claim.Submit(NewPolicy(), Claimant, description, Today, Now));

        Assert.Equal(RuleError.BadInput, ex.Error);
    }

    [Fact]
    public void Submit_ByOfficer_ThrowsForbidden()
    {
        var ex = Assert.Throws<ClaimRuleException>(() =>
            Claim.Submit(NewPolicy(), Officer, "Rear bumper damaged", Today, Now));

        Assert.Equal(RuleError.Forbidden, ex.Error);
    }

    [Fact]
    public void Submit_OnOtherClaimantsPolicy_ThrowsNotFound()
    {
        var ex = Assert.Throws<ClaimRuleException>(() =>
            Claim.Submit(NewPolicy(), OtherClaimant, "Rear bumper damaged", Today, Now));

        Assert.Equal(RuleError.NotFound, ex.Error);
    }

    // ---------- Pick up ----------

    [Fact]
    public void PickUp_SubmittedClaim_AssignsOfficerAndMovesToUnderReview()
    {
        var claim = SubmittedClaim();

        claim.PickUp(Officer, Now);

        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        Assert.Equal(Officer.Id, claim.AssignedOfficerId);
        var row = claim.StatusHistory.Last();
        Assert.Equal(ClaimStatus.Submitted, row.FromStatus);
        Assert.Equal(ClaimStatus.UnderReview, row.ToStatus);
        Assert.Equal(Officer.Id, row.ChangedByUserId);
    }

    [Fact]
    public void PickUp_AlreadyAssignedToOtherOfficer_ThrowsConflict()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.PickUp(OtherOfficer, Now));
    }

    [Fact]
    public void PickUp_AlreadyAssignedToSameOfficer_ThrowsConflict()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.PickUp(Officer, Now));
    }

    [Fact]
    public void PickUp_ByClaimant_ThrowsForbidden()
    {
        var claim = SubmittedClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.PickUp(Claimant, Now));
    }

    [Fact]
    public void PickUp_ClosedClaim_ThrowsConflict()
    {
        var claim = SettledClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.PickUp(OtherOfficer, Now));
    }

    // ---------- Set reserve ----------

    [Theory]
    [InlineData(0)]
    [InlineData(15_000.50)]
    public void SetReserve_ByAssignedOfficer_SetsAmountWithoutStatusChange(decimal amount)
    {
        var claim = UnderReviewClaim();
        var historyCount = claim.StatusHistory.Count;

        claim.SetReserve(Officer, amount);

        Assert.Equal(amount, claim.ReserveAmount);
        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        Assert.Equal(historyCount, claim.StatusHistory.Count);
    }

    [Fact]
    public void SetReserve_WhileAwaitingInfo_IsAllowed()
    {
        var claim = AwaitingInfoClaim();

        claim.SetReserve(Officer, 2_000m);

        Assert.Equal(2_000m, claim.ReserveAmount);
    }

    [Fact]
    public void SetReserve_Negative_ThrowsBadInput()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.BadInput, () => claim.SetReserve(Officer, -1m));
    }

    [Fact]
    public void SetReserve_ByOtherOfficer_ThrowsForbidden()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.SetReserve(OtherOfficer, 100m));
    }

    [Fact]
    public void SetReserve_ByClaimant_ThrowsForbidden()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.SetReserve(Claimant, 100m));
    }

    [Fact]
    public void SetReserve_ClosedClaim_ThrowsConflict()
    {
        var claim = SettledClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.SetReserve(Officer, 100m));
    }

    // ---------- Ask question ----------

    [Fact]
    public void AskQuestion_UnderReview_CreatesOpenRequestAndMovesToAwaitingInfo()
    {
        var claim = UnderReviewClaim();

        claim.AskQuestion(Officer, "Please send photos.", Now);

        Assert.Equal(ClaimStatus.AwaitingInfo, claim.Status);
        var request = Assert.Single(claim.InformationRequests);
        Assert.Equal("Please send photos.", request.Question);
        Assert.Equal(Officer.Id, request.AskedByOfficerId);
        Assert.Null(request.Answer);
        Assert.Equal(ClaimStatus.AwaitingInfo, claim.StatusHistory.Last().ToStatus);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AskQuestion_EmptyQuestion_ThrowsBadInput(string question)
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.BadInput, () => claim.AskQuestion(Officer, question, Now));
    }

    [Fact]
    public void AskQuestion_ByOtherOfficer_ThrowsForbidden()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.AskQuestion(OtherOfficer, "Photos?", Now));
    }

    [Fact]
    public void AskQuestion_ByClaimant_ThrowsForbidden()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.AskQuestion(Claimant, "Photos?", Now));
    }

    [Fact]
    public void AskQuestion_WhileAwaitingInfo_ThrowsConflict()
    {
        var claim = AwaitingInfoClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.AskQuestion(Officer, "Another question?", Now));
    }

    [Fact]
    public void AskQuestion_ClosedClaim_ThrowsConflict()
    {
        var claim = RejectedClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.AskQuestion(Officer, "Photos?", Now));
    }

    // ---------- Answer question ----------

    [Fact]
    public void AnswerQuestion_ByOwner_AnswersRequestAndMovesToUnderReview()
    {
        var claim = AwaitingInfoClaim();

        claim.AnswerQuestion(Claimant, "Report number 12345.", Now);

        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        var request = Assert.Single(claim.InformationRequests);
        Assert.Equal("Report number 12345.", request.Answer);
        Assert.Equal(Now, request.AnsweredAt);
        var row = claim.StatusHistory.Last();
        Assert.Equal(ClaimStatus.AwaitingInfo, row.FromStatus);
        Assert.Equal(ClaimStatus.UnderReview, row.ToStatus);
        Assert.Equal(Claimant.Id, row.ChangedByUserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AnswerQuestion_EmptyAnswer_ThrowsBadInput(string answer)
    {
        var claim = AwaitingInfoClaim();
        AssertRuleFails(claim, RuleError.BadInput, () => claim.AnswerQuestion(Claimant, answer, Now));
    }

    [Fact]
    public void AnswerQuestion_ByOtherClaimant_ThrowsNotFound()
    {
        var claim = AwaitingInfoClaim();
        AssertRuleFails(claim, RuleError.NotFound, () => claim.AnswerQuestion(OtherClaimant, "Answer", Now));
    }

    [Fact]
    public void AnswerQuestion_ByOfficer_ThrowsForbidden()
    {
        var claim = AwaitingInfoClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.AnswerQuestion(Officer, "Answer", Now));
    }

    [Fact]
    public void AnswerQuestion_WhenNoQuestionOpen_ThrowsConflict()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.AnswerQuestion(Claimant, "Answer", Now));
    }

    [Fact]
    public void AnswerQuestion_ClosedClaim_ThrowsConflict()
    {
        var claim = SettledClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.AnswerQuestion(Claimant, "Answer", Now));
    }

    // ---------- Settle ----------

    [Fact]
    public void Settle_UnderReview_SetsAmountAndMovesToSettled()
    {
        var claim = UnderReviewClaim();

        claim.Settle(Officer, 1_000m, Now);

        Assert.Equal(ClaimStatus.Settled, claim.Status);
        Assert.Equal(1_000m, claim.SettlementAmount);
        Assert.Equal(ClaimStatus.Settled, claim.StatusHistory.Last().ToStatus);
    }

    [Fact]
    public void Settle_AmountEqualToCoverageLimit_IsAllowed()
    {
        var claim = UnderReviewClaim();

        claim.Settle(Officer, 50_000m, Now);

        Assert.Equal(ClaimStatus.Settled, claim.Status);
        Assert.Equal(50_000m, claim.SettlementAmount);
    }

    [Fact]
    public void Settle_AmountAboveCoverageLimit_ThrowsBadInput()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.BadInput, () => claim.Settle(Officer, 50_000.01m, Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Settle_AmountNotPositive_ThrowsBadInput(decimal amount)
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.BadInput, () => claim.Settle(Officer, amount, Now));
    }

    [Fact]
    public void Settle_WhileAwaitingInfo_ThrowsConflict()
    {
        var claim = AwaitingInfoClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.Settle(Officer, 1_000m, Now));
    }

    [Fact]
    public void Settle_SubmittedClaimNotPickedUp_ThrowsForbidden()
    {
        var claim = SubmittedClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.Settle(Officer, 1_000m, Now));
    }

    [Fact]
    public void Settle_ByOtherOfficer_ThrowsForbidden()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.Settle(OtherOfficer, 1_000m, Now));
    }

    [Fact]
    public void Settle_ByClaimant_ThrowsForbidden()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.Settle(Claimant, 1_000m, Now));
    }

    [Fact]
    public void Settle_AlreadySettled_ThrowsConflict()
    {
        var claim = SettledClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.Settle(Officer, 2_000m, Now));
    }

    // ---------- Reject ----------

    [Fact]
    public void Reject_UnderReview_SetsReasonAndMovesToRejected()
    {
        var claim = UnderReviewClaim();

        claim.Reject(Officer, "Not covered by the policy.", Now);

        Assert.Equal(ClaimStatus.Rejected, claim.Status);
        Assert.Equal("Not covered by the policy.", claim.RejectionReason);
        Assert.Equal(ClaimStatus.Rejected, claim.StatusHistory.Last().ToStatus);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Reject_EmptyReason_ThrowsBadInput(string reason)
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.BadInput, () => claim.Reject(Officer, reason, Now));
    }

    [Fact]
    public void Reject_WhileAwaitingInfo_ThrowsConflict()
    {
        var claim = AwaitingInfoClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.Reject(Officer, "Not covered.", Now));
    }

    [Fact]
    public void Reject_ByOtherOfficer_ThrowsForbidden()
    {
        var claim = UnderReviewClaim();
        AssertRuleFails(claim, RuleError.Forbidden, () => claim.Reject(OtherOfficer, "Not covered.", Now));
    }

    [Fact]
    public void Reject_SettledClaim_ThrowsConflict()
    {
        var claim = SettledClaim();
        AssertRuleFails(claim, RuleError.Conflict, () => claim.Reject(Officer, "Not covered.", Now));
    }
}
