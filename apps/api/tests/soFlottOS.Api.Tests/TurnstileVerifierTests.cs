using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using soFlottOS.Api.Common;
using soFlottOS.Api.Services.Email;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class TurnstileVerifierTests
{
    [Theory]
    [InlineData("soflott.de", "contact")]
    [InlineData("soflott.com", "contact")]
    [InlineData("soflott.de", "login")]
    [InlineData("soflott.de", "signup")]
    [InlineData("soflott.de", "password_reset")]
    public async Task ValidatesWithSecretAndChecksHostnameAndAction(string hostname, string action)
    {
        using var handler = new Handler(async (request, _) =>
        {
            Assert.Equal("https://challenges.cloudflare.com/turnstile/v0/siteverify", request.RequestUri!.ToString());
            Assert.Equal("application/x-www-form-urlencoded", request.Content!.Headers.ContentType!.MediaType);
            Assert.Equal("secret=test-secret&response=token&remoteip=203.0.113.5", await request.Content.ReadAsStringAsync());
            return Response(JsonSerializer.Serialize(new { success = true, hostname, action }));
        });
        using var client = Client(handler);
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.5");
        await Verifier(client, context: context).VerifyAsync("token", action, CancellationToken.None);
    }

    [Theory]
    [InlineData("{\"success\":false,\"error-codes\":[\"timeout-or-duplicate\"]}")]
    [InlineData("{\"success\":true,\"hostname\":\"attacker.example\",\"action\":\"contact\"}")]
    [InlineData("{\"success\":true,\"hostname\":\"soflott.de\",\"action\":\"signup\"}")]
    [InlineData("{\"success\":true}")]
    public async Task RejectsExpiredReplayedWrongHostOrWrongActionTokens(string body)
    {
        using var handler = new Handler((_, _) => Task.FromResult(Response(body)));
        using var client = Client(handler);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Verifier(client).VerifyAsync("token", "contact", CancellationToken.None));
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("null")]
    [InlineData("{\"success\":false,\"error-codes\":[\"invalid-input-secret\"]}")]
    public async Task ProviderFailuresAreExplicitNotSuccess(string body)
    {
        using var handler = new Handler((_, _) => Task.FromResult(Response(body)));
        using var client = Client(handler);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Verifier(client).VerifyAsync("token", "contact", CancellationToken.None));
    }

    [Fact]
    public async Task MissingSecretAndNetworkFailureFailClosedAndPreserveCancellation()
    {
        using var handler = new Handler((_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            throw new HttpRequestException("network details");
        });
        using var client = Client(handler);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Verifier(client, new TurnstileOptions()).VerifyAsync("token", "contact", CancellationToken.None));
        var verifier = Verifier(client);
        await Assert.ThrowsAsync<ForbiddenException>(() => verifier.VerifyAsync("token", "contact", CancellationToken.None));
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => verifier.VerifyAsync("token", "contact", cancelled.Token));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public async Task InvalidTokenNeverCallsSiteverify(string? token)
    {
        using var handler = new Handler((_, _) => throw new InvalidOperationException("Siteverify must not be called."));
        using var client = Client(handler);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Verifier(client).VerifyAsync(token, "contact", CancellationToken.None));
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Verifier(client).VerifyAsync(new string('x', 2049), "contact", CancellationToken.None));
    }

    [Fact]
    public async Task EmptyHostnameAllowlistNeverCallsSiteverify()
    {
        using var handler = new Handler((_, _) => throw new InvalidOperationException("Siteverify must not be called."));
        using var client = Client(handler);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Verifier(client, new TurnstileOptions { Secret = "test-secret", ExpectedActions = ["contact"] })
                .VerifyAsync("token", "contact", CancellationToken.None));
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("preview.localhost")]
    public void ProductionRejectsLocalFrontendHostnames(string hostname)
    {
        var options = new TurnstileOptions { ExpectedHostnames = [hostname] };
        Assert.Throws<InvalidOperationException>(() => options.Validate(isDevelopment: false));
        options.Validate(isDevelopment: true);
    }

    [Fact]
    public void ReadsExactSpecVariablesAndRejectsInvalidHostnameLists()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["TURNSTILE_SECRET"] = "test-secret",
            ["TURNSTILE_EXPECTED_HOSTNAMES"] = " soflott.de,soflott.com, ",
            ["TURNSTILE_EXPECTED_ACTIONS"] = "login, signup,contact,password_reset"
        }).Build();
        var options = TurnstileOptions.Read(configuration);
        Assert.Equal("test-secret", options.Secret);
        Assert.Equal(["soflott.de", "soflott.com"], options.ExpectedHostnames);
        Assert.Equal(["login", "signup", "contact", "password_reset"], options.ExpectedActions);
        options.Validate(isDevelopment: false);
        Assert.Throws<InvalidOperationException>(() =>
            new TurnstileOptions { ExpectedHostnames = ["https://soflott.com"] }.Validate(isDevelopment: false));
    }

    [Fact]
    public void ProductionReadinessRequiresSecretHostsAndEveryAction()
    {
        var actions = new[] { "login", "signup", "contact", "password_reset" };
        new TurnstileOptions { Secret = "secret", ExpectedHostnames = ["soflott.de"], ExpectedActions = actions }.Validate(false);
        Assert.Throws<InvalidOperationException>(() => new TurnstileOptions { ExpectedHostnames = ["soflott.de"], ExpectedActions = actions }.Validate(false));
        Assert.Throws<InvalidOperationException>(() => new TurnstileOptions { Secret = "secret", ExpectedActions = actions }.Validate(false));
        foreach (var missing in actions)
            Assert.Throws<InvalidOperationException>(() => new TurnstileOptions
            {
                Secret = "secret", ExpectedHostnames = ["soflott.de"],
                ExpectedActions = actions.Where(action => action != missing).ToArray()
            }.Validate(false));
        new TurnstileOptions().Validate(true);
    }

    [Fact]
    public void ForwardingCredentialsMustBeDistinctAndLongEnough()
    {
        var credential = new string('a', 32);
        Assert.Throws<InvalidOperationException>(() => new TurnstileOptions
            { ProxySecret = credential, AdapterSecret = credential }.Validate(true));
        Assert.Throws<InvalidOperationException>(() => new TurnstileOptions { AdapterSecret = "short" }.Validate(true));
        new TurnstileOptions { ProxySecret = credential, AdapterSecret = new string('b', 32) }.Validate(true);
    }

    [Theory]
    [InlineData("timeout")]
    [InlineData("http")]
    [InlineData("unknown-action")]
    [InlineData("missing-secret")]
    public async Task InfrastructureAndConfigurationFailuresRejectWithoutRetry(string failure)
    {
        var calls = 0;
        using var handler = new Handler((_, _) =>
        {
            calls++;
            if (failure == "timeout") throw new TaskCanceledException();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        });
        using var client = Client(handler);
        var options = failure == "missing-secret" ? new TurnstileOptions
            { ExpectedHostnames = ["soflott.de"], ExpectedActions = ["contact"] } : Options();
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Verifier(client, options).VerifyAsync("token", failure == "unknown-action" ? "unknown" : "contact", CancellationToken.None));
        Assert.Equal(failure is "missing-secret" or "unknown-action" ? 0 : 1, calls);
    }

    [Fact]
    public async Task RejectionLogsReasonCodesHostActionAndRequestIdWithoutCredentials()
    {
        using var handler = new Handler((_, _) => Task.FromResult(Response(
            "{\"success\":false,\"hostname\":\"soflott.de\",\"action\":\"contact\",\"error-codes\":[\"timeout-or-duplicate\"]}")));
        using var client = Client(handler);
        var logger = new CaptureLogger();
        var context = new DefaultHttpContext { TraceIdentifier = "request-123" };
        var verifier = new TurnstileVerifier(client, Options(), new HttpContextAccessor { HttpContext = context }, logger);
        await Assert.ThrowsAsync<ForbiddenException>(() => verifier.VerifyAsync("private-token", "contact", CancellationToken.None));
        Assert.Contains("siteverify_rejected", logger.Message);
        Assert.Contains("timeout-or-duplicate", logger.Message);
        Assert.Contains("soflott.de", logger.Message);
        Assert.Contains("contact", logger.Message);
        Assert.Contains("request-123", logger.Message);
        Assert.DoesNotContain("private-token", logger.Message);
        Assert.DoesNotContain("test-secret", logger.Message);
    }

    private static TurnstileOptions Options() => new()
    {
        Secret = "test-secret", ExpectedHostnames = ["soflott.de", "soflott.com"],
        ExpectedActions = ["contact", "login", "signup", "password_reset"]
    };
    private static TurnstileVerifier Verifier(HttpClient client, TurnstileOptions? options = null, HttpContext? context = null) =>
        new(client, options ?? Options(), new HttpContextAccessor { HttpContext = context }, NullLogger<TurnstileVerifier>.Instance);
    private static HttpResponseMessage Response(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };
    private static HttpClient Client(HttpMessageHandler handler) => new(handler) { BaseAddress = new Uri("https://challenges.cloudflare.com/turnstile/v0/") };
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => send(request, ct);
    }
    private sealed class CaptureLogger : ILogger<TurnstileVerifier>
    {
        public string Message { get; private set; } = string.Empty;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Message = formatter(state, exception);
    }
}
