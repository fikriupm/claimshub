namespace ClaimsHub.Api.Claims;

public enum ClaimStatus
{
    Submitted,
    UnderReview,
    AwaitingInfo,
    Settled,
    Rejected
}

public static class ClaimStatusExtensions
{
    // Closed claims (Settled, Rejected) can never change again.
    public static bool IsOpen(this ClaimStatus status) => status is not (ClaimStatus.Settled or ClaimStatus.Rejected);
}
