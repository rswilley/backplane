using System.ComponentModel.DataAnnotations;

namespace Backplane.Host.Dashboard;

internal sealed record BackplaneOptions
{
    /// <summary>The dashboard file, relative to the content root unless absolute.</summary>
    [Required]
    public string DashboardFile { get; init; } = "backplane.yml";

    public ForwardedHeadersSettings ForwardedHeaders { get; init; } = new();

    public DataProtectionSettings DataProtection { get; init; } = new();

    public AuthenticationSettings Authentication { get; init; } = new();
}

internal sealed record AuthenticationSettings
{
    public OidcSettings Oidc { get; init; } = new();
}

/// <summary>Sign-in against any OpenID Connect provider. The client secret comes from user-secrets or an environment variable only.</summary>
internal sealed record OidcSettings
{
    /// <summary>The provider's issuer URL, such as <c>https://id.example.com/realms/main</c>.</summary>
    public string? Authority { get; init; }

    public string? ClientId { get; init; }

    public string? ClientSecret { get; init; }

    /// <summary>Scopes to request, separated by spaces or commas.</summary>
    public string Scopes { get; init; } = "openid profile email";
}

/// <summary>Reverse proxies whose <c>X-Forwarded-*</c> headers are trusted, on top of loopback, which is always trusted.</summary>
internal sealed record ForwardedHeadersSettings
{
    /// <summary>Proxy IP addresses, such as <c>172.18.0.2</c>.</summary>
    public IReadOnlyList<string> KnownProxies { get; init; } = [];

    /// <summary>Proxy networks in CIDR notation, such as <c>172.16.0.0/12</c>.</summary>
    public IReadOnlyList<string> KnownNetworks { get; init; } = [];
}

internal sealed record DataProtectionSettings
{
    /// <summary>Where Data Protection keys are stored. When unset, ASP.NET Core's default location is used.</summary>
    public string? KeyDirectory { get; init; }

    /// <summary>Isolates this app's keys. Keep it fixed so keys stay valid across versions.</summary>
    [Required]
    public string ApplicationName { get; init; } = "Backplane";
}
