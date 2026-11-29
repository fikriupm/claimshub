namespace ClaimsHub.Api.Policies;

public record PolicyResponse(int Id, string PolicyNumber, string Market, PolicyType Type, string Currency);
