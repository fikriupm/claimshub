namespace ClaimsHub.Api.Claims;

public class ClaimStatusHistory
{
    private ClaimStatusHistory() { }

    public int Id { get; private set; }
    public int ClaimId { get; private set; }
    public ClaimStatus? FromStatus { get; private set; }
    public ClaimStatus ToStatus { get; private set; }
    public int ChangedByUserId { get; private set; }
    public DateTime ChangedAt { get; private set; }
}
