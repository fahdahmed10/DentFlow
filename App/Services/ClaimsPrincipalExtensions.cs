using System.Security.Claims;

namespace App.Services;

public static class ClaimsPrincipalExtensions
{
    // Used to fill CreatedById / UpdatedById and ownership checks. The id always comes from the login cookie, never from form input.
    public static string GetUserId(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? throw new InvalidOperationException("No user id claim found. Is this action protected with [Authorize]?");
    }
}
