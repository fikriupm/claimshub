using System.ComponentModel.DataAnnotations;
using ClaimsHub.Api.Policies;

namespace ClaimsHub.Api.Claims;

public class Claim
{
    private Claim() { }

    public int Id { get; private set; }
    public int PolicyId { get; private set; }
    public Policy Policy { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public DateOnly IncidentDate { get; private set; }
    public ClaimStatus Status { get; private set; }
    public int? AssignedOfficerId { get; private set; }
    public decimal ReserveAmount { get; private set; }
    public decimal? SettlementAmount { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime SubmittedAt { get; private set; }

    // Maps to the PostgreSQL xmin system column (Npgsql concurrency token).
    [Timestamp]
    public uint Version { get; private set; }

    public List<ClaimStatusHistory> StatusHistory { get; private set; } = [];
    public List<InformationRequest> InformationRequests { get; private set; } = [];
}
