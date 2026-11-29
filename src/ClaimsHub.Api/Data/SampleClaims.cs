using ClaimsHub.Api.Claims;

namespace ClaimsHub.Api.Data;

// Demo claims made through the Claim methods, so each one has a real status history.
// They are not sent to Kafka, so they make no notifications.
public static class SampleClaims
{
    public static void Add(ClaimsDbContext db, DateTime nowUtc)
    {
        // IDs from SeedData.
        var users = db.Users.ToDictionary(u => u.Id);
        var policies = db.Policies.ToDictionary(p => p.Id);
        var (claimant1, claimant2, officer1, officer2) = (users[1], users[2], users[3], users[4]);

        DateTime DaysAgo(int days) => nowUtc.AddDays(-days);
        DateOnly DateDaysAgo(int days) => DateOnly.FromDateTime(DaysAgo(days));

        // Open: in the queue.
        var queued = Claim.Submit(policies[1], claimant1, "Windscreen cracked by a stone on the highway.", DateDaysAgo(2), DaysAgo(1));

        // Open: under review, with a reserve.
        var flood = Claim.Submit(policies[2], claimant1, "Kitchen flooded after a pipe burst.", DateDaysAgo(12), DaysAgo(10));
        flood.PickUp(officer1, DaysAgo(9));
        flood.SetReserve(officer1, 15_000m);

        var mirror = Claim.Submit(policies[3], claimant1, "Side mirror broken in a car park.", DateDaysAgo(5), DaysAgo(4));
        mirror.PickUp(officer1, DaysAgo(3));
        mirror.SetReserve(officer1, 800m);

        // Open: waiting for the claimant's answer.
        var roof = Claim.Submit(policies[4], claimant2, "Storm damaged part of the roof.", DateDaysAgo(8), DaysAgo(7));
        roof.PickUp(officer2, DaysAgo(6));
        roof.SetReserve(officer2, 40_000m);
        roof.AskQuestion(officer2, "Please send photos of the roof damage.", DaysAgo(5));

        // Closed: settled. Its reserve must not count in the exposure report.
        var collision = Claim.Submit(policies[5], claimant2, "Car hit from behind at a junction.", DateDaysAgo(30), DaysAgo(28));
        collision.PickUp(officer1, DaysAgo(27));
        collision.SetReserve(officer1, 80_000m);
        collision.Settle(officer1, 75_000m, DaysAgo(20));

        // Closed: rejected.
        var basement = Claim.Submit(policies[6], claimant2, "Water damage in the basement.", DateDaysAgo(40), DaysAgo(35));
        basement.PickUp(officer2, DaysAgo(34));
        basement.Reject(officer2, "Flood damage is not covered by this policy.", DaysAgo(30));

        db.Claims.AddRange(queued, flood, mirror, roof, collision, basement);
        db.SaveChanges();
    }
}
