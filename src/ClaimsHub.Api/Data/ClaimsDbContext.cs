using ClaimsHub.Api.Claims;
using ClaimsHub.Api.Notifications;
using ClaimsHub.Api.Policies;
using ClaimsHub.Api.Users;
using Microsoft.EntityFrameworkCore;

namespace ClaimsHub.Api.Data;

public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimStatusHistory> ClaimStatusHistory => Set<ClaimStatusHistory>();
    public DbSet<InformationRequest> InformationRequests => Set<InformationRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        // Text, not numbers: a stored number would point to the wrong value if the enum order changed.
        configurationBuilder.Properties<ClaimStatus>().HaveConversion<string>();
        configurationBuilder.Properties<UserRole>().HaveConversion<string>();
        configurationBuilder.Properties<PolicyType>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Policy>().HasOne<User>().WithMany().HasForeignKey(p => p.ClaimantId);
        modelBuilder.Entity<Claim>().HasOne<User>().WithMany().HasForeignKey(c => c.AssignedOfficerId);
        modelBuilder.Entity<ClaimStatusHistory>().HasOne<User>().WithMany().HasForeignKey(h => h.ChangedByUserId);
        modelBuilder.Entity<InformationRequest>().HasOne<User>().WithMany().HasForeignKey(r => r.AskedByOfficerId);
        modelBuilder.Entity<Notification>().HasOne<User>().WithMany().HasForeignKey(n => n.UserId);
        modelBuilder.Entity<Notification>().HasOne<Claim>().WithMany().HasForeignKey(n => n.ClaimId);
        modelBuilder.Entity<Notification>().HasOne<ClaimStatusHistory>().WithMany().HasForeignKey(n => n.StatusHistoryId);
        // Kafka can deliver an event twice. The database keeps only one notification per status change.
        modelBuilder.Entity<Notification>().HasIndex(n => n.StatusHistoryId).IsUnique();

        modelBuilder.Entity<User>().HasData(SeedData.Users);
        modelBuilder.Entity<Policy>().HasData(SeedData.Policies);
    }
}
