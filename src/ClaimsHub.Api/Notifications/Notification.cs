namespace ClaimsHub.Api.Notifications;

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ClaimId { get; set; }
    public int StatusHistoryId { get; set; }
    public required string Message { get; set; }
    public DateTime CreatedAt { get; set; }
}
