using System.Security.Claims;
using ClaimsHub.Api.Data;
using ClaimsHub.Api.Users;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ClaimsHub.Api.Claims;

public static class ClaimEndpoints
{
    public static void MapClaimEndpoints(this IEndpointRouteBuilder app)
    {
        var claims = app.MapGroup("/api/claims").WithTags("Claims");

        claims.MapPost("/", SubmitClaim).RequireAuthorization(p => p.RequireRole(nameof(UserRole.Claimant)));
        claims.MapGet("/mine", ListMyClaims).RequireAuthorization(p => p.RequireRole(nameof(UserRole.Claimant)));
        claims.MapGet("/{id:int}", GetClaim);
    }

    private static async Task<Created<ClaimDetailResponse>> SubmitClaim(
        SubmitClaimRequest request, ClaimsPrincipal principal, ClaimsDbContext db)
    {
        // The login handler loaded this user into the same DbContext, so FindAsync makes no second query.
        var claimant = (await db.Users.FindAsync(principal.GetUserId()))!;
        // Same error as "not your policy" in Claim.Submit, so policy IDs cannot be probed.
        var policy = await db.Policies.FindAsync(request.PolicyId)
            ?? throw new ClaimRuleException(RuleError.NotFound, "Policy not found.");

        var claim = Claim.Submit(policy, claimant, request.Description!, request.IncidentDate!.Value, DateTime.UtcNow);
        db.Claims.Add(claim);
        await db.SaveChangesAsync();

        return TypedResults.Created($"/api/claims/{claim.Id}", ClaimDetailResponse.From(claim, showReserve: false));
    }

    private static async Task<Ok<List<ClaimSummaryResponse>>> ListMyClaims(ClaimsPrincipal principal, ClaimsDbContext db)
    {
        var userId = principal.GetUserId();
        var myClaims = await db.Claims
            .Where(c => c.Policy.ClaimantId == userId)
            .OrderByDescending(c => c.SubmittedAt)
            .Select(c => new ClaimSummaryResponse(
                c.Id, c.Policy.PolicyNumber, c.Policy.Market, c.Policy.Type, c.Policy.Currency,
                c.Status, c.IncidentDate, c.SubmittedAt))
            .ToListAsync();

        return TypedResults.Ok(myClaims);
    }

    private static async Task<Ok<ClaimDetailResponse>> GetClaim(int id, ClaimsPrincipal principal, ClaimsDbContext db)
    {
        var claim = await db.Claims
            .AsNoTracking()
            .Include(c => c.Policy)
            .Include(c => c.StatusHistory)
            .Include(c => c.InformationRequests)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == id);

        var isOfficer = principal.IsOfficer();
        // A claimant gets the same 404 for a missing claim and for another person's claim.
        if (claim is null || (!isOfficer && claim.Policy.ClaimantId != principal.GetUserId()))
            throw new ClaimRuleException(RuleError.NotFound, "Claim not found.");

        return TypedResults.Ok(ClaimDetailResponse.From(claim, showReserve: isOfficer));
    }
}
