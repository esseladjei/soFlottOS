using System.Net;

namespace soFlottOS.Api.Common;

public sealed class TurnstileOptions
{
    public string Secret { get; init; } = string.Empty;
    public string[] ExpectedHostnames { get; init; } = [];
    public string[] ExpectedActions { get; init; } = [];
    public string ProxySecret { get; init; } = string.Empty;

    public static TurnstileOptions Read(IConfiguration configuration) => new()
    {
        Secret = configuration["TURNSTILE_SECRET"]?.Trim() ?? string.Empty,
        ExpectedHostnames = Split(configuration["TURNSTILE_EXPECTED_HOSTNAMES"]),
        ExpectedActions = Split(configuration["TURNSTILE_EXPECTED_ACTIONS"]),
        ProxySecret = configuration["TURNSTILE_PROXY_SECRET"] ?? string.Empty
    };

    public void Validate(bool isDevelopment)
    {
        if (ExpectedHostnames.Any(hostname => Uri.CheckHostName(hostname) == UriHostNameType.Unknown))
            throw new InvalidOperationException("TURNSTILE_EXPECTED_HOSTNAMES must contain exact hostnames without URLs or ports.");
        if (!isDevelopment && ExpectedHostnames.Any(hostname =>
                hostname.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                hostname.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
                IPAddress.TryParse(hostname, out var address) && IPAddress.IsLoopback(address)))
            throw new InvalidOperationException("Production TURNSTILE_EXPECTED_HOSTNAMES must not contain localhost or loopback addresses.");
        if (ExpectedActions.Any(action => action.Length is < 1 or > 32 ||
                action.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('_' or '-'))))
            throw new InvalidOperationException("TURNSTILE_EXPECTED_ACTIONS contains an invalid action.");
        if (ProxySecret.Length is > 0 and < 32)
            throw new InvalidOperationException("TURNSTILE_PROXY_SECRET must contain at least 32 characters.");
    }

    private static string[] Split(string? value) =>
        (value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
