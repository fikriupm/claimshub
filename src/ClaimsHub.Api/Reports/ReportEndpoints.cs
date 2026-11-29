using ClaimsHub.Api.Data;
using ClaimsHub.Api.Users;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ClaimsHub.Api.Reports;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var reports = app.MapGroup("/api/reports").WithTags("Reports")
            .RequireAuthorization(p => p.RequireRole(nameof(UserRole.Officer)));

        reports.MapGet("/workload", GetWorkload);
        reports.MapGet("/exposure", GetExposure);
    }

    private static async Task<Ok<List<OfficerWorkloadResponse>>> GetWorkload(ClaimsDbContext db)
    {
        var officers = await db.Users
            .Where(u => u.Role == UserRole.Officer)
            .Select(u => new OfficerInput(u.Id, u.Name))
            .ToListAsync();
        var claims = await db.Claims
            .Where(c => c.AssignedOfficerId != null)
            .Select(c => new WorkloadClaimInput(c.AssignedOfficerId, c.Status, c.SubmittedAt))
            .ToListAsync();

        return TypedResults.Ok(ReportCalculator.Workload(officers, claims, DateTime.UtcNow));
    }

    private static async Task<Ok<List<ExposureResponse>>> GetExposure(ClaimsDbContext db)
    {
        var claims = await db.Claims
            .Select(c => new ExposureClaimInput(c.Policy.Market, c.Policy.Type, c.Policy.Currency, c.Status, c.ReserveAmount))
            .ToListAsync();

        return TypedResults.Ok(ReportCalculator.Exposure(claims));
    }
}
