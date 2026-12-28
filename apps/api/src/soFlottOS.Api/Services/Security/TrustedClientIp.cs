using System.Net;
using System.Security.Cryptography;
using System.Text;
using soFlottOS.Api.Common;

namespace soFlottOS.Api.Services.Security;

public static class TrustedClientIp
{
    public static void Apply(HttpContext context, TurnstileOptions options)
    {
        if (string.IsNullOrEmpty(options.ProxySecret)) return;
        var suppliedKey = context.Request.Headers["X-Soflott-Proxy-Key"].ToString();
        if (!CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey)),
                SHA256.HashData(Encoding.UTF8.GetBytes(options.ProxySecret))))
            return;

        var value = context.Request.Headers["CF-Connecting-IP"].ToString();
        if (string.IsNullOrEmpty(value))
            value = context.Request.Headers["X-Soflott-Client-IP"].ToString();
        if (IPAddress.TryParse(value, out var address))
            context.Connection.RemoteIpAddress = address;
    }
}
