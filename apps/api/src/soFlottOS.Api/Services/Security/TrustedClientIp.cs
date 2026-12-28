using System.Net;
using System.Security.Cryptography;
using System.Text;
using soFlottOS.Api.Common;

namespace soFlottOS.Api.Services.Security;

public static class TrustedClientIp
{
    public static void Apply(HttpContext context, TurnstileOptions options)
    {
        var headers = context.Request.Headers;
        if (Matches(headers["X-Soflott-Adapter-Key"].ToString(), options.AdapterSecret) &&
            IPAddress.TryParse(headers["X-Soflott-Client-IP"].ToString(), out var adapterAddress))
        {
            context.Connection.RemoteIpAddress = adapterAddress;
            return;
        }

        if (Matches(headers["X-Soflott-Proxy-Key"].ToString(), options.ProxySecret) &&
            IPAddress.TryParse(headers["CF-Connecting-IP"].ToString(), out var address))
            context.Connection.RemoteIpAddress = address;
    }

    private static bool Matches(string supplied, string expected) =>
        !string.IsNullOrEmpty(expected) && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(supplied)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
}
