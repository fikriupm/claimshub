using ClaimsHub.Api.Claims;
using ClaimsHub.Api.Policies;

namespace ClaimsHub.Api.Reports;

public record OfficerInput(int Id, string Name);

public record WorkloadClaimInput(int? AssignedOfficerId, ClaimStatus Status, DateTime SubmittedAt);

public record ExposureClaimInput(string Market, PolicyType Type, string Currency, ClaimStatus Status, decimal ReserveAmount);

// No database here, so unit tests can call these with plain lists.
public static class ReportCalculator
{
    // Every officer gets a row, also an officer with no claims.
    // Age is counted from submission: that is how long the claimant has waited.
    public static List<OfficerWorkloadResponse> Workload(
        IEnumerable<OfficerInput> officers, IEnumerable<WorkloadClaimInput> claims, DateTime nowUtc)
    {
        var claimsByOfficer = claims
            .Where(c => c.AssignedOfficerId is not null)
            .ToLookup(c => c.AssignedOfficerId!.Value);

        return officers
            .OrderBy(o => o.Id)
            .Select(officer =>
            {
                var assigned = claimsByOfficer[officer.Id].ToList();
                var open = assigned.Where(c => c.Status.IsOpen()).ToList();
                int? oldestOpenAgeDays = open.Count == 0 ? null : (nowUtc - open.Min(c => c.SubmittedAt)).Days;

                return new OfficerWorkloadResponse(
                    officer.Id, officer.Name, open.Count, assigned.Count - open.Count, oldestOpenAgeDays);
            })
            .ToList();
    }

    // Currency is part of the group key, so amounts in different currencies are never added together.
    public static List<ExposureResponse> Exposure(IEnumerable<ExposureClaimInput> claims) =>
        claims
            .Where(c => c.Status.IsOpen())
            .GroupBy(c => (c.Market, c.Type, c.Currency))
            .Select(g => new ExposureResponse(g.Key.Market, g.Key.Type, g.Key.Currency, g.Count(), g.Sum(c => c.ReserveAmount)))
            .OrderBy(r => r.Market).ThenBy(r => r.Type).ThenBy(r => r.Currency)
            .ToList();
}
