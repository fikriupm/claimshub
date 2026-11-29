using ClaimsHub.Api.Policies;

namespace ClaimsHub.Api.Reports;

// OldestOpenClaimAgeDays is null when the officer has no open claim.
public record OfficerWorkloadResponse(
    int OfficerId, string OfficerName, int OpenClaims, int ClosedClaims, int? OldestOpenClaimAgeDays);

public record ExposureResponse(string Market, PolicyType Type, string Currency, int OpenClaims, decimal TotalReserve);
