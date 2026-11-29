namespace ClaimsHub.Api.Claims;

public class ClaimStatusHistory
{
    private ClaimStatusHistory() { }

    internal ClaimStatusHistory(ClaimStatus? fromStatus, ClaimStatus toStatus, int changedByUserId, DateTime changedAt)
    {
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedByUserId = changedByUserId;
        ChangedAt = changedAt;
    }

    public int Id { get; private set; }
    public int ClaimId { get; private set; }
    public ClaimStatus? FromStatus { get; private set; }
    public ClaimStatus ToStatus { get; private set; }
    public int ChangedByUserId { get; private set; }
    public DateTime ChangedAt { get; private set; }
}
