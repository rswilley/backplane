using System.Security.Claims;

namespace Backplane.Host.Authentication;

/// <summary>Reads who the signed-in user is from standard OIDC claims, whichever provider issued them.</summary>
internal static class UserDisplayName
{
    public const string SubjectClaim = "sub";

    /// <summary>The <c>name</c> claim, then <c>preferred_username</c>, then <c>email</c>, then the <c>sub</c> claim.</summary>
    public static string For(ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);

        foreach (var claim in (string[])["name", "preferred_username", "email", SubjectClaim])
        {
            var value = user.FindFirst(claim)?.Value;
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return "Signed in";
    }
}
