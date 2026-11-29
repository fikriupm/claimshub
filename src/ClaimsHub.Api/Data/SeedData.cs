using ClaimsHub.Api.Policies;
using ClaimsHub.Api.Users;

namespace ClaimsHub.Api.Data;

public static class SeedData
{
    public static readonly User[] Users =
    [
        new() { Id = 1, Name = "Claimant 1", Role = UserRole.Claimant },
        new() { Id = 2, Name = "Claimant 2", Role = UserRole.Claimant },
        new() { Id = 3, Name = "Officer 1", Role = UserRole.Officer },
        new() { Id = 4, Name = "Officer 2", Role = UserRole.Officer },
    ];

    public static readonly Policy[] Policies =
    [
        new() { Id = 1, PolicyNumber = "MY-MOTOR-001", ClaimantId = 1, Market = "MY", Currency = "MYR", Type = PolicyType.Motor, CoverageLimit = 50_000m },
        new() { Id = 2, PolicyNumber = "MY-PROPERTY-001", ClaimantId = 1, Market = "MY", Currency = "MYR", Type = PolicyType.Property, CoverageLimit = 500_000m },
        new() { Id = 3, PolicyNumber = "SG-MOTOR-001", ClaimantId = 1, Market = "SG", Currency = "SGD", Type = PolicyType.Motor, CoverageLimit = 20_000m },
        new() { Id = 4, PolicyNumber = "SG-PROPERTY-001", ClaimantId = 2, Market = "SG", Currency = "SGD", Type = PolicyType.Property, CoverageLimit = 200_000m },
        new() { Id = 5, PolicyNumber = "TH-MOTOR-001", ClaimantId = 2, Market = "TH", Currency = "THB", Type = PolicyType.Motor, CoverageLimit = 500_000m },
        new() { Id = 6, PolicyNumber = "TH-PROPERTY-001", ClaimantId = 2, Market = "TH", Currency = "THB", Type = PolicyType.Property, CoverageLimit = 5_000_000m },
    ];
}
