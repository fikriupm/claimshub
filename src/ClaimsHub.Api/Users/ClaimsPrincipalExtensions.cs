using System.Security.Claims;

namespace ClaimsHub.Api.Users;

public static class ClaimsPrincipalExtensions
{
    // Only call this on an authenticated user: UserIdAuthenticationHandler always sets the ID.
    public static int GetUserId(this ClaimsPrincipal principal) =>
        int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static bool IsOfficer(this ClaimsPrincipal principal) =>
        principal.IsInRole(nameof(UserRole.Officer));
}
