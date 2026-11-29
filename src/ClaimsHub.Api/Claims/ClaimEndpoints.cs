using System.Linq.Expressions;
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

        // The role check runs before the endpoint code, so a wrong role never reaches the database.
        claims.MapGet("/{id:int}", GetClaim);

        var claimant = claims.MapGroup("").RequireAuthorization(p => p.RequireRole(nameof(UserRole.Claimant)));
        claimant.MapPost("/", SubmitClaim);
        claimant.MapGet("/mine", ListMyClaims);
        claimant.MapPost("/{id:int}/answer", AnswerQuestion);

        var officer = claims.MapGroup("").RequireAuthorization(p => p.RequireRole(nameof(UserRole.Officer)));
        officer.MapGet("/queue", ListQueue);
        officer.MapGet("/assigned", ListMyAssignedClaims);
        officer.MapPost("/{id:int}/pickup", PickUpClaim);
        officer.MapPut("/{id:int}/reserve", SetReserve);
        officer.MapPost("/{id:int}/questions", AskQuestion);
        officer.MapPost("/{id:int}/settle", SettleClaim);
        officer.MapPost("/{id:int}/reject", RejectClaim);
    }

    private static async Task<Created<ClaimDetailResponse>> SubmitClaim(
        SubmitClaimRequest request, ClaimsPrincipal principal, ClaimsDbContext db, ClaimEventPublisher events)
    {
        var claimant = await LoadCurrentUserAsync(principal, db);
        // Same error as "not your policy" in Claim.Submit, so policy IDs cannot be probed.
        var policy = await db.Policies.FindAsync(request.PolicyId)
            ?? throw new ClaimRuleException(RuleError.NotFound, "Policy not found.");

        var claim = Claim.Submit(policy, claimant, request.Description!, request.IncidentDate!.Value, DateTime.UtcNow);
        db.Claims.Add(claim);
        await db.SaveChangesAsync();
        events.PublishStatusChanges(claim, claim.StatusHistory);

        return TypedResults.Created($"/api/claims/{claim.Id}", ClaimDetailResponse.From(claim, showReserve: false));
    }

    private static async Task<Ok<List<ClaimSummaryResponse>>> ListMyClaims(ClaimsPrincipal principal, ClaimsDbContext db)
    {
        var userId = principal.GetUserId();
        var myClaims = await db.Claims
            .Where(c => c.Policy.ClaimantId == userId)
            .OrderByDescending(c => c.SubmittedAt)
            .Select(ToSummary)
            .ToListAsync();

        return TypedResults.Ok(myClaims);
    }

    private static async Task<Ok<ClaimDetailResponse>> GetClaim(int id, ClaimsPrincipal principal, ClaimsDbContext db)
    {
        var claim = await FindClaimWithDetailsAsync(id, db);

        var isOfficer = principal.IsOfficer();
        // A claimant gets the same 404 for a missing claim and for another person's claim.
        if (!isOfficer && claim.Policy.ClaimantId != principal.GetUserId())
            throw new ClaimRuleException(RuleError.NotFound, "Claim not found.");

        return TypedResults.Ok(ClaimDetailResponse.From(claim, showReserve: isOfficer));
    }

    // Oldest first, so no claim waits forever.
    private static async Task<Ok<List<ClaimSummaryResponse>>> ListQueue(ClaimsDbContext db)
    {
        var queue = await db.Claims
            .Where(c => c.AssignedOfficerId == null && c.Status == ClaimStatus.Submitted)
            .OrderBy(c => c.SubmittedAt)
            .Select(ToSummary)
            .ToListAsync();

        return TypedResults.Ok(queue);
    }

    // Open claims only (closed ones need no work), oldest first.
    private static async Task<Ok<List<ClaimSummaryResponse>>> ListMyAssignedClaims(ClaimsPrincipal principal, ClaimsDbContext db)
    {
        var officerId = principal.GetUserId();
        var assigned = await db.Claims
            .Where(c => c.AssignedOfficerId == officerId
                && c.Status != ClaimStatus.Settled && c.Status != ClaimStatus.Rejected)
            .OrderBy(c => c.SubmittedAt)
            .Select(ToSummary)
            .ToListAsync();

        return TypedResults.Ok(assigned);
    }

    private static Task<Ok<ClaimDetailResponse>> PickUpClaim(int id, ClaimsPrincipal principal, ClaimsDbContext db, ClaimEventPublisher events) =>
        ApplyClaimActionAsync(id, principal, db, events, (claim, officer) => claim.PickUp(officer, DateTime.UtcNow));

    private static Task<Ok<ClaimDetailResponse>> SetReserve(int id, AmountRequest request, ClaimsPrincipal principal, ClaimsDbContext db, ClaimEventPublisher events) =>
        ApplyClaimActionAsync(id, principal, db, events, (claim, officer) => claim.SetReserve(officer, request.Amount!.Value));

    private static Task<Ok<ClaimDetailResponse>> AskQuestion(int id, AskQuestionRequest request, ClaimsPrincipal principal, ClaimsDbContext db, ClaimEventPublisher events) =>
        ApplyClaimActionAsync(id, principal, db, events, (claim, officer) => claim.AskQuestion(officer, request.Question!, DateTime.UtcNow));

    // Claim.AnswerQuestion returns 404 to a claimant who does not own the claim.
    private static Task<Ok<ClaimDetailResponse>> AnswerQuestion(int id, AnswerQuestionRequest request, ClaimsPrincipal principal, ClaimsDbContext db, ClaimEventPublisher events) =>
        ApplyClaimActionAsync(id, principal, db, events, (claim, claimant) => claim.AnswerQuestion(claimant, request.Answer!, DateTime.UtcNow));

    private static Task<Ok<ClaimDetailResponse>> SettleClaim(int id, AmountRequest request, ClaimsPrincipal principal, ClaimsDbContext db, ClaimEventPublisher events) =>
        ApplyClaimActionAsync(id, principal, db, events, (claim, officer) => claim.Settle(officer, request.Amount!.Value, DateTime.UtcNow));

    private static Task<Ok<ClaimDetailResponse>> RejectClaim(int id, RejectClaimRequest request, ClaimsPrincipal principal, ClaimsDbContext db, ClaimEventPublisher events) =>
        ApplyClaimActionAsync(id, principal, db, events, (claim, officer) => claim.Reject(officer, request.Reason!, DateTime.UtcNow));

    // Load, run one Claim method, save, publish. The xmin token makes the save fail if someone else saved first.
    private static async Task<Ok<ClaimDetailResponse>> ApplyClaimActionAsync(
        int id, ClaimsPrincipal principal, ClaimsDbContext db, ClaimEventPublisher events, Action<Claim, User> action)
    {
        var user = await LoadCurrentUserAsync(principal, db);
        var claim = await FindClaimWithDetailsAsync(id, db);
        var historyCountBefore = claim.StatusHistory.Count;

        action(claim, user);
        await db.SaveChangesAsync();
        // New history rows are added at the end of the list.
        events.PublishStatusChanges(claim, claim.StatusHistory.Skip(historyCountBefore));

        return TypedResults.Ok(ClaimDetailResponse.From(claim, showReserve: principal.IsOfficer()));
    }

    // The login handler loaded this user into the same DbContext, so FindAsync makes no second query.
    private static async Task<User> LoadCurrentUserAsync(ClaimsPrincipal principal, ClaimsDbContext db) =>
        (await db.Users.FindAsync(principal.GetUserId()))!;

    private static async Task<Claim> FindClaimWithDetailsAsync(int id, ClaimsDbContext db) =>
        await db.Claims
            .Include(c => c.Policy)
            .Include(c => c.StatusHistory)
            .Include(c => c.InformationRequests)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == id)
        ?? throw new ClaimRuleException(RuleError.NotFound, "Claim not found.");

    private static readonly Expression<Func<Claim, ClaimSummaryResponse>> ToSummary = c => new ClaimSummaryResponse(
        c.Id, c.Policy.PolicyNumber, c.Policy.Market, c.Policy.Type, c.Policy.Currency,
        c.Status, c.IncidentDate, c.SubmittedAt);
}
