using System.Security.Claims;
using ClaimsHub.Api.Data;
using ClaimsHub.Api.Users;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ClaimsHub.Api.Notifications;

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var notifications = app.MapGroup("/api/notifications").WithTags("Notifications")
            .RequireAuthorization(p => p.RequireRole(nameof(UserRole.Claimant)));

        notifications.MapGet("/mine", ListMyNotifications);
    }

    private static async Task<Ok<List<NotificationResponse>>> ListMyNotifications(ClaimsPrincipal principal, ClaimsDbContext db)
    {
        var userId = principal.GetUserId();
        var mine = await db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Select(n => new NotificationResponse(n.Id, n.ClaimId, n.Message, n.CreatedAt))
            .ToListAsync();

        return TypedResults.Ok(mine);
    }
}
