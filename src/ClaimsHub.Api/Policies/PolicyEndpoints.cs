using System.Security.Claims;
using ClaimsHub.Api.Data;
using ClaimsHub.Api.Users;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ClaimsHub.Api.Policies;

public static class PolicyEndpoints
{
    public static void MapPolicyEndpoints(this IEndpointRouteBuilder app)
    {
        var policies = app.MapGroup("/api/policies").WithTags("Policies")
            .RequireAuthorization(p => p.RequireRole(nameof(UserRole.Claimant)));

        // The claimant picks one of these when they submit a claim.
        policies.MapGet("/mine", ListMyPolicies);
    }

    private static async Task<Ok<List<PolicyResponse>>> ListMyPolicies(ClaimsPrincipal principal, ClaimsDbContext db)
    {
        var userId = principal.GetUserId();
        var mine = await db.Policies
            .Where(p => p.ClaimantId == userId)
            .OrderBy(p => p.PolicyNumber)
            .Select(p => new PolicyResponse(p.Id, p.PolicyNumber, p.Market, p.Type, p.Currency))
            .ToListAsync();

        return TypedResults.Ok(mine);
    }
}
