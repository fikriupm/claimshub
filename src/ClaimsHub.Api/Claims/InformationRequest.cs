namespace ClaimsHub.Api.Claims;

public class InformationRequest
{
    private InformationRequest() { }

    public int Id { get; private set; }
    public int ClaimId { get; private set; }
    public string Question { get; private set; } = null!;
    public int AskedByOfficerId { get; private set; }
    public DateTime AskedAt { get; private set; }
    public string? Answer { get; private set; }
    public DateTime? AnsweredAt { get; private set; }
}
