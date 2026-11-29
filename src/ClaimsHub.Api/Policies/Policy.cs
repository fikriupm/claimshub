namespace ClaimsHub.Api.Policies;

public enum PolicyType
{
    Motor,
    Property
}

public class Policy
{
    public int Id { get; set; }
    public required string PolicyNumber { get; set; }
    public int ClaimantId { get; set; }
    public required string Market { get; set; }
    public required string Currency { get; set; }
    public PolicyType Type { get; set; }
    public decimal CoverageLimit { get; set; }
}
