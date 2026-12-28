using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace soFlottOS.Api.Services.Security;

public static class TrustedProxyConfiguration
{
    public static void Configure(ForwardedHeadersOptions options, IConfiguration configuration)
    {
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var value in configuration.GetSection("Proxy:KnownProxies").Get<string[]>() ?? [])
            options.KnownProxies.Add(IPAddress.Parse(value));
        // ASP.NET treats two empty trust lists as "trust all", so disable the
        // middleware until at least one verified ingress address is configured.
        options.ForwardedHeaders = options.KnownProxies.Count == 0
            ? ForwardedHeaders.None
            : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    }
}
