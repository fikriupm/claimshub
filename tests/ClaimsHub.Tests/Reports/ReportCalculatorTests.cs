using ClaimsHub.Api.Claims;
using ClaimsHub.Api.Policies;
using ClaimsHub.Api.Reports;

namespace ClaimsHub.Tests.Reports;

public class ReportCalculatorTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
    private static readonly OfficerInput Officer = new(3, "Officer 1");
    private static readonly OfficerInput OtherOfficer = new(4, "Officer 2");

    // ---------- Workload ----------

    [Fact]
    public void Workload_CountsOpenAndClosedClaimsAndAgeOfOldestOpenClaim()
    {
        WorkloadClaimInput[] claims =
        [
            new(Officer.Id, ClaimStatus.UnderReview, Now.AddDays(-3)),
            new(Officer.Id, ClaimStatus.AwaitingInfo, Now.AddDays(-10)),
            new(Officer.Id, ClaimStatus.Settled, Now.AddDays(-40)),
            new(Officer.Id, ClaimStatus.Rejected, Now.AddDays(-50)),
        ];

        var row = Assert.Single(ReportCalculator.Workload([Officer], claims, Now));

        Assert.Equal(new OfficerWorkloadResponse(Officer.Id, Officer.Name, 2, 2, 10), row);
    }

    [Fact]
    public void Workload_OfficerWithNoClaims_ShowsZeros()
    {
        WorkloadClaimInput[] claims = [new(Officer.Id, ClaimStatus.UnderReview, Now.AddDays(-1))];

        var rows = ReportCalculator.Workload([Officer, OtherOfficer], claims, Now);

        Assert.Equal(new OfficerWorkloadResponse(OtherOfficer.Id, OtherOfficer.Name, 0, 0, null), rows[1]);
    }

    [Fact]
    public void Workload_OfficerWithOnlyClosedClaims_HasNoOldestOpenAge()
    {
        WorkloadClaimInput[] claims = [new(Officer.Id, ClaimStatus.Settled, Now.AddDays(-5))];

        var row = Assert.Single(ReportCalculator.Workload([Officer], claims, Now));

        Assert.Equal(new OfficerWorkloadResponse(Officer.Id, Officer.Name, 0, 1, null), row);
    }

    [Fact]
    public void Workload_UnassignedClaims_AreNotCounted()
    {
        WorkloadClaimInput[] claims = [new(null, ClaimStatus.Submitted, Now.AddDays(-2))];

        var row = Assert.Single(ReportCalculator.Workload([Officer], claims, Now));

        Assert.Equal(0, row.OpenClaims);
    }

    // ---------- Exposure ----------

    [Fact]
    public void Exposure_SumsReservesOfOpenClaimsInTheSameGroup()
    {
        ExposureClaimInput[] claims =
        [
            new("MY", PolicyType.Motor, "MYR", ClaimStatus.UnderReview, 1_000.50m),
            new("MY", PolicyType.Motor, "MYR", ClaimStatus.AwaitingInfo, 2_000.25m),
            new("MY", PolicyType.Motor, "MYR", ClaimStatus.Submitted, 0m),
        ];

        var row = Assert.Single(ReportCalculator.Exposure(claims));

        Assert.Equal(new ExposureResponse("MY", PolicyType.Motor, "MYR", 3, 3_000.75m), row);
    }

    [Fact]
    public void Exposure_ClosedClaims_AreIgnored()
    {
        ExposureClaimInput[] claims =
        [
            new("MY", PolicyType.Motor, "MYR", ClaimStatus.UnderReview, 1_000m),
            new("MY", PolicyType.Motor, "MYR", ClaimStatus.Settled, 50_000m),
            new("MY", PolicyType.Motor, "MYR", ClaimStatus.Rejected, 70_000m),
            new("SG", PolicyType.Property, "SGD", ClaimStatus.Settled, 9_000m),
        ];

        var row = Assert.Single(ReportCalculator.Exposure(claims));

        Assert.Equal(new ExposureResponse("MY", PolicyType.Motor, "MYR", 1, 1_000m), row);
    }

    [Fact]
    public void Exposure_DifferentCurrencies_AreNeverAddedTogether()
    {
        // Same market and type, two currencies: two rows, never one mixed total.
        ExposureClaimInput[] claims =
        [
            new("SG", PolicyType.Motor, "SGD", ClaimStatus.UnderReview, 100m),
            new("SG", PolicyType.Motor, "USD", ClaimStatus.UnderReview, 200m),
        ];

        var rows = ReportCalculator.Exposure(claims);

        Assert.Equal(
            [
                new ExposureResponse("SG", PolicyType.Motor, "SGD", 1, 100m),
                new ExposureResponse("SG", PolicyType.Motor, "USD", 1, 200m),
            ],
            rows);
    }

    [Fact]
    public void Exposure_NoOpenClaims_ReturnsEmptyList()
    {
        ExposureClaimInput[] claims = [new("TH", PolicyType.Property, "THB", ClaimStatus.Rejected, 5_000m)];

        Assert.Empty(ReportCalculator.Exposure(claims));
    }
}
