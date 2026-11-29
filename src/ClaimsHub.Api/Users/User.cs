namespace ClaimsHub.Api.Users;

public enum UserRole
{
    Claimant,
    Officer
}

public class User
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public UserRole Role { get; set; }
}
