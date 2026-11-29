namespace ClaimsHub.Api.Notifications;

public record NotificationResponse(int Id, int ClaimId, string Message, DateTime CreatedAt);
