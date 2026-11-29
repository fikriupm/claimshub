namespace ClaimsHub.Api.Claims;

public enum RuleError
{
    BadInput,
    Forbidden,
    NotFound,
    Conflict
}

public class ClaimRuleException(RuleError error, string message) : Exception(message)
{
    public RuleError Error { get; } = error;
}
