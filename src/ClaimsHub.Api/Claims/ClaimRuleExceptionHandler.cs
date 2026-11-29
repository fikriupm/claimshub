using Microsoft.AspNetCore.Diagnostics;

namespace ClaimsHub.Api.Claims;

// Turns a broken business rule into a ProblemDetails response.
// Other exceptions are not handled here, so UseExceptionHandler returns a generic 500.
public class ClaimRuleExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ClaimRuleException ruleException)
            return false;

        httpContext.Response.StatusCode = ruleException.Error switch
        {
            RuleError.BadInput => StatusCodes.Status400BadRequest,
            RuleError.Forbidden => StatusCodes.Status403Forbidden,
            RuleError.NotFound => StatusCodes.Status404NotFound,
            RuleError.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        };

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Detail = ruleException.Message },
        });
    }
}
