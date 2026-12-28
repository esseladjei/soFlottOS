using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Endpoints;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Email;
using soFlottOS.Api.Services.Security;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class AuthTurnstileTests
{
    [Theory]
    [InlineData("123")]
    [InlineData("{\"invalid\":true}")]
    public void MalformedTokenRejectsBeforeBinding(string json)
    {
        Assert.Throws<MalformedTurnstileTokenException>(() =>
            JsonSerializer.Deserialize<LoginRequest>($"{{\"turnstileToken\":{json}}}", new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    [Theory]
    [InlineData("login", "login")]
    [InlineData("register/client", "signup")]
    [InlineData("forgot-password", "password_reset")]
    [InlineData("reset-password", "password_reset")]
    public async Task AuthEndpointsGateActionsAndRejectReplay(string path, string action)
    {
        using var database = new EmailTestDatabase();
        var auth = new Auth();
        var providerCalls = 0;
        var seen = new HashSet<string>();
        using var handler = new Handler(async (request, ct) =>
        {
            providerCalls++;
            var fields = (await request.Content!.ReadAsStringAsync(ct)).Split('&')
                .Select(part => part.Split('=', 2))
                .ToDictionary(part => part[0], part => Uri.UnescapeDataString(part[1]));
            var token = fields["response"];
            var success = seen.Add(token);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new Dictionary<string, object?>
                {
                    ["success"] = success, ["hostname"] = "soflott.de", ["action"] = action,
                    ["error-codes"] = success ? Array.Empty<string>() : new[] { "timeout-or-duplicate" }
                })
            };
        });
        using var provider = new HttpClient(handler) { BaseAddress = new Uri("https://challenges.cloudflare.com/turnstile/v0/") };
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton<IAuthService>(auth);
        builder.Services.AddSingleton(new PasswordResetService(database.Context, new BCryptPasswordHasher(),
            new PasswordResetEmailOutbox(database.Context, EmailSamples.Options(), new EphemeralDataProtectionProvider()),
            EmailSamples.Options(), TimeProvider.System));
        builder.Services.AddSingleton<ITurnstileVerifier>(new TurnstileVerifier(provider, new TurnstileOptions
        {
            Secret = "test-secret", ExpectedHostnames = ["soflott.de"], ExpectedActions = [action]
        }, new HttpContextAccessor(), NullLogger<TurnstileVerifier>.Instance));
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddAuthorization();
        builder.Services.AddValidation();
        builder.Services.AddRateLimiter(options => options.AddFixedWindowLimiter("auth", limiter =>
        {
            limiter.PermitLimit = 100;
            limiter.Window = TimeSpan.FromMinutes(1);
        }));
        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.UseRateLimiter();
        app.MapAuthEndpoints();
        await app.StartAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(Assert.Single(app.Urls)) };
            var body = Payload();
            foreach (var token in new object?[] { null, "", " ", new string('x', 2049), 123, new { invalid = true } })
            {
                body["turnstileToken"] = token;
                using var denied = await client.PostAsJsonAsync($"/api/auth/{path}", body);
                Assert.True(denied.StatusCode == HttpStatusCode.Forbidden,
                    $"{path} ({token?.GetType().Name ?? "null"}): {denied.StatusCode}: {await denied.Content.ReadAsStringAsync()}");
                Assert.DoesNotContain("test-secret", await denied.Content.ReadAsStringAsync());
            }
            Assert.Equal(0, providerCalls);
            Assert.Equal(0, auth.Calls);
            Assert.Empty(database.Context.EmailMessages);

            body["turnstileToken"] = "fresh-token";
            using var first = await client.PostAsJsonAsync($"/api/auth/{path}", body);
            Assert.Equal(path switch
            {
                "register/client" => HttpStatusCode.Created,
                "forgot-password" => HttpStatusCode.NoContent,
                "reset-password" => HttpStatusCode.BadRequest,
                _ => HttpStatusCode.OK
            }, first.StatusCode);
            var actionCalls = auth.Calls;
            using var replay = await client.PostAsJsonAsync($"/api/auth/{path}", body);
            Assert.Equal(HttpStatusCode.Forbidden, replay.StatusCode);
            Assert.Equal(2, providerCalls);
            Assert.Equal(actionCalls, auth.Calls);
        }
        finally { await app.StopAsync(); }
    }

    [Theory]
    [InlineData("adapter", "198.51.100.7", "edge", "203.0.113.1", "198.51.100.7")]
    [InlineData("edge", "198.51.100.7", "edge", "203.0.113.1", "203.0.113.1")]
    [InlineData("", "198.51.100.7", "edge", "203.0.113.1", "203.0.113.1")]
    [InlineData("wrong", "198.51.100.7", "edge", "203.0.113.1", "203.0.113.1")]
    [InlineData("adapter", "bad", "edge", "203.0.113.1", "203.0.113.1")]
    [InlineData("adapter", "198.51.100.7,203.0.113.1", "", "", "127.0.0.1")]
    [InlineData("", "198.51.100.7", "wrong", "203.0.113.1", "127.0.0.1")]
    [InlineData("", "198.51.100.7", "edge", "bad", "127.0.0.1")]
    public void VisitorIpRequiresAuthenticatedForwarding(string adapterKey, string visitorIp, string edgeKey, string edgeIp, string expected)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Loopback;
        context.Request.Headers["X-Soflott-Adapter-Key"] = adapterKey;
        context.Request.Headers["X-Soflott-Proxy-Key"] = edgeKey;
        context.Request.Headers["X-Soflott-Client-IP"] = visitorIp;
        context.Request.Headers["CF-Connecting-IP"] = edgeIp;
        TrustedClientIp.Apply(context, new TurnstileOptions { ProxySecret = "edge", AdapterSecret = "adapter" });
        Assert.Equal(IPAddress.Parse(expected), context.Connection.RemoteIpAddress);
    }

    [Theory]
    [InlineData(null, "127.0.0.1", "127.0.0.1")]
    [InlineData("192.0.2.10", "192.0.2.11", "192.0.2.11")]
    [InlineData("192.0.2.10", "192.0.2.10", "198.51.100.7")]
    public async Task ForwardedHeadersRequireExplicitlyConfiguredIngress(string? knownProxy, string remote, string expected)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(knownProxy is null
            ? new Dictionary<string, string?>()
            : new Dictionary<string, string?> { ["Proxy:KnownProxies:0"] = knownProxy }).Build();
        var options = new ForwardedHeadersOptions();
        TrustedProxyConfiguration.Configure(options, config);
        var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, Options.Create(options));
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        context.Request.Headers["X-Forwarded-For"] = "198.51.100.7";
        await middleware.Invoke(context);
        Assert.Equal(IPAddress.Parse(expected), context.Connection.RemoteIpAddress);
    }

    [Fact]
    public void InvalidIngressAddressFailsConfiguration()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Proxy:KnownProxies:0"] = "not-an-address" }).Build();
        Assert.Throws<FormatException>(() => TrustedProxyConfiguration.Configure(new ForwardedHeadersOptions(), config));
    }

    private static Dictionary<string, object?> Payload() => new()
    {
        ["email"] = "unknown@example.com", ["password"] = "ValidPassword123!",
        ["companyName"] = "Example", ["contactPerson"] = "Alex", ["phone"] = "12345",
        ["street"] = "Example 1", ["city"] = "Berlin", ["postalCode"] = "10115", ["country"] = "Germany",
        ["locale"] = "de", ["token"] = new string('A', 64)
    };

    private sealed class Auth : IAuthService
    {
        public int Calls { get; private set; }
        private AuthResponse Response() { Calls++; return new(1, "unknown@example.com", "Alex", "Client", "session-token", DateTimeOffset.UtcNow.AddHours(1), 1); }
        public Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) => Task.FromResult(Response());
        public Task<AuthResponse> RegisterClientAsync(RegisterClientRequest request, CancellationToken cancellationToken = default) => Task.FromResult(Response());
        public Task<AuthResponse> RegisterDriverAsync(RegisterDriverRequest request, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<CurrentUserResponse> GetCurrentUserAsync(CurrentUser currentUser, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => send(request, ct);
    }
}
