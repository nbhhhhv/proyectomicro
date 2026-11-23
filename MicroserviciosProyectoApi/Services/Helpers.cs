using System.Security.Claims;

namespace Proyecto.Services;

public static class UserClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal p) =>
        int.Parse(p.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    public static bool IsAdmin(this ClaimsPrincipal p) =>
        p.FindFirst(ClaimTypes.Role)?.Value == "True";
}

public static class NameRules
{
    private static readonly char[] Invalid =
        Path.GetInvalidFileNameChars().Concat(new[] { '/', '\\' }).Distinct().ToArray();

    public static bool IsValid(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= 200
        && name != "." && name != ".."
        && name.IndexOfAny(Invalid) < 0;
}
