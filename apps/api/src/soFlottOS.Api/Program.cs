using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Data.Repositories;
using soFlottOS.Api.Endpoints;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Pricing;
using soFlottOS.Api.Services.Notifications;
using soFlottOS.Api.Services.Security;
using soFlottOS.Api.Services.Email;
using soFlottOS.Api.Services.BillingDocuments;

// ---------------------------------------------------------------------------
// Startup file ("composition root").
// It does four things, in this order:
//   1. read and validate configuration,
//   2. register every class the app needs (dependency injection),
//   3. build the HTTP pipeline (security, errors, routing),
//   4. prepare the database and start listening.
// ---------------------------------------------------------------------------

var builder = WebApplication.CreateBuilder(args);

// --- 1. Configuration ------------------------------------------------------
// Each options object is validated now so a bad deployment fails fast and loudly.
var jwtOptions = ReadOptions<JwtOptions>(builder.Configuration, JwtOptions.SectionName);
jwtOptions.Validate();

var pricingOptions = ReadOptions<PricingOptions>(builder.Configuration, PricingOptions.SectionName);
pricingOptions.Validate();

var routingOptions = ReadOptions<RoutingOptions>(builder.Configuration, RoutingOptions.SectionName);
routingOptions.Validate();

var notificationOptions = ReadOptions<NotificationOptions>(builder.Configuration, NotificationOptions.SectionName);
notificationOptions.Validate();

var invoicingOptions = ReadOptions<InvoicingOptions>(builder.Configuration, InvoicingOptions.SectionName);
invoicingOptions.Validate();

var emailOptions = ReadOptions<EmailOptions>(builder.Configuration, EmailOptions.SectionName);
emailOptions.Validate();
var turnstileOptions = TurnstileOptions.Read(builder.Configuration);
turnstileOptions.Validate(builder.Environment.IsDevelopment());
emailOptions.ValidateInvoicing(invoicingOptions);
if (emailOptions.Enabled && !builder.Environment.IsDevelopment() &&
    new Uri(emailOptions.FrontendBaseUrl).Scheme != Uri.UriSchemeHttps)
    throw new InvalidOperationException("Production email links require an HTTPS Email:FrontendBaseUrl.");

var seedOptions = ReadOptions<SeedOptions>(builder.Configuration, SeedOptions.SectionName);
seedOptions.Validate();

var privacyOptions = ReadOptions<PrivacyOptions>(builder.Configuration, PrivacyOptions.SectionName);
privacyOptions.Validate();

var databaseOptions = ReadOptions<DatabaseOptions>(builder.Configuration, DatabaseOptions.SectionName);
var billingAutomationOptions = builder.Configuration.GetSection("BillingAutomation").Get<BillingAutomationOptions>() ?? new();
billingAutomationOptions.Validate();

builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton(pricingOptions);
builder.Services.AddSingleton(routingOptions);
builder.Services.AddSingleton(notificationOptions);
builder.Services.AddSingleton(invoicingOptions);
builder.Services.AddSingleton(seedOptions);
builder.Services.AddSingleton(databaseOptions);
builder.Services.AddSingleton(emailOptions);
builder.Services.AddSingleton(turnstileOptions);
builder.Services.AddSingleton(privacyOptions);
builder.Services.AddSingleton(billingAutomationOptions);
builder.Services.AddSingleton(TimeProvider.System);
// --- 2. Dependency injection ----------------------------------------------

// 2a. Database (data layer).
var connectionString = NormalizePostgresConnectionString(
    builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings:Postgres is missing."));
var seedDemo = args.Contains("--seed-demo", StringComparer.Ordinal);
if (seedDemo)
    DevelopmentDemoSeeder.ValidateTarget(builder.Environment.EnvironmentName, connectionString);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure()));

// Data Protection keys live in the database so tokens (e.g. password reset) survive restarts and deploys.
builder.Services.AddDataProtection()
    .SetApplicationName("soFlottOS")
    .PersistKeysToDbContext<AppDbContext>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IConsentRepository, ConsentRepository>();
builder.Services.AddScoped<IPrivacyRequestRepository, PrivacyRequestRepository>();
builder.Services.AddScoped<DataSeeder>();
builder.Services.AddScoped<PricingSeeder>();
builder.Services.AddScoped<DevelopmentDemoSeeder>();

// 2b. Business logic (service layer).
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<MessageLocale>();
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddScoped<PasswordResetEmailOutbox>();
builder.Services.AddScoped<AccountSessionValidator>();
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<DigitalOpportunityService>();
builder.Services.AddScoped<DigitalContractService>();
builder.Services.AddScoped<ExpressContractService>();
builder.Services.AddScoped<ExpressContractPricingService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<BookingAvailabilityService>();
builder.Services.AddScoped<IConsentService, ConsentService>();
builder.Services.AddScoped<IPrivacyRequestService, PrivacyRequestService>();
builder.Services.AddScoped<IDriverService, DriverService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<BillingWorkService>();
builder.Services.AddScoped<BillingInvoiceService>();
builder.Services.AddBillingDocuments(builder.Configuration);
builder.Services.AddHostedService<BillingAutomationWorker>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPricingAuditService, PricingAuditService>();
builder.Services.AddScoped<ICostConfigurationService, CostConfigurationService>();
builder.Services.AddScoped<IPricingProfileService, PricingProfileService>();
builder.Services.AddScoped<IPricingCalculationService, PricingCalculationService>();
builder.Services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<INotificationQueue, NotificationQueue>();
builder.Services.AddScoped<IEmailRepository, EmailRepository>();
builder.Services.AddScoped<IEmailQueue, EmailQueue>();
builder.Services.AddScoped<IEmailCommunications, EmailCommunications>();
builder.Services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();
builder.Services.AddScoped<EmailDispatcher>();
builder.Services.AddScoped<IBusinessTransaction, BusinessTransaction>();

// 2c. Outbound HTTP integrations.
builder.Services.AddMemoryCache();

builder.Services.AddHttpClient<IRoutingService, RoutingService>(client =>
{
    client.BaseAddress = new Uri(routingOptions.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(routingOptions.TimeoutSeconds);
});

// Address lookup talks to two different hosts, so it builds absolute URLs itself.
builder.Services.AddHttpClient<IGeocodingService, GeocodingService>(client =>
    client.Timeout = TimeSpan.FromSeconds(routingOptions.TimeoutSeconds));

builder.Services.AddHttpClient<INotificationSender, NotificationSender>(client =>
    client.BaseAddress = new Uri(notificationOptions.BaseUrl));

// Background job that delivers queued SMS notifications.
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddHttpClient<IEmailSender, ResendEmailSender>(client =>
{
    client.BaseAddress = new Uri("https://api.resend.com/");
    client.Timeout = TimeSpan.FromSeconds(emailOptions.TimeoutSeconds);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHostedService<EmailWorker>();
builder.Services.AddHttpClient<ITurnstileVerifier, TurnstileVerifier>(client =>
{
    client.BaseAddress = new Uri("https://challenges.cloudflare.com/turnstile/v0/");
    client.Timeout = TimeSpan.FromSeconds(10);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<IEnquiryService, EnquiryService>();

// Daily job that deletes consent evidence and finished privacy requests once their retention expires.
builder.Services.AddHostedService<DataRetentionService>();

// 2d. Web layer.
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(options =>
    // Send enums as readable strings ("Pending") instead of numbers.
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddValidation();

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// JWT authentication: who are you?
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var validator = context.HttpContext.RequestServices.GetRequiredService<AccountSessionValidator>();
                if (context.Principal is null ||
                    !await validator.IsCurrentAsync(context.Principal, context.HttpContext.RequestAborted))
                    context.Fail("This session is no longer valid. Please sign in again.");
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

// Role-based authorization: what may you do? (see [Authorize(Roles = ...)] on controllers)
builder.Services.AddAuthorization();

// Only the Next.js frontend may call this API from a browser.
builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    if (allowedOrigins.Length == 0)
    {
        return;
    }

    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
}));

// Basic abuse protection: 100 requests/minute per IP, 5/minute on the auth endpoints,
// 10/minute per IP on the public privacy endpoints (consent evidence and data requests).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("enquiries", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // The IP only keys the in-memory counter; it is never stored or logged.
    options.AddPolicy("privacy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// /healthz tells Docker or a load balancer whether the API (and PostgreSQL) is alive.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

// Only explicitly trusted ingress proxies may supply X-Forwarded-*.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var value in builder.Configuration.GetSection("Proxy:KnownProxies").Get<string[]>() ?? [])
        options.KnownProxies.Add(System.Net.IPAddress.Parse(value));
});

var app = builder.Build();
if (turnstileOptions.ExpectedHostnames.Length == 0 || turnstileOptions.ExpectedActions.Length == 0 ||
    string.IsNullOrEmpty(turnstileOptions.Secret))
    app.Logger.LogWarning("Turnstile configuration is incomplete; protected actions will return 403.");
if (!app.Environment.IsDevelopment() && string.IsNullOrEmpty(turnstileOptions.ProxySecret))
    app.Logger.LogWarning("TURNSTILE_PROXY_SECRET is not configured; visitor IP forwarding is disabled.");

if (seedDemo)
{
    var demoPassword = builder.Configuration["DemoSeed:Password"]
                       ?? throw new InvalidOperationException("Run npm run seed:demo to provide protected local demo credentials.");
    PasswordPolicy.Validate(demoPassword);
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await database.Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DevelopmentDemoSeeder>().SeedAsync(demoPassword);
    }
    await app.DisposeAsync();
    return;
}

// --- 3. HTTP pipeline (order matters) --------------------------------------
app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    TrustedClientIp.Apply(context, turnstileOptions);
    await next(context);
});
app.UseExceptionHandler();

// The proxy handles HTTP->HTTPS; the container itself only listens on plain HTTP.
if (!app.Environment.IsDevelopment() && !string.Equals(
        Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase))
{
    app.UseHttpsRedirection();
}

app.UseCors("frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    // Machine readable API description at /openapi/v1.json
    app.MapOpenApi();
}

app.MapHealthChecks("/healthz").AllowAnonymous();
app.MapControllers();
app.MapAuthEndpoints();
app.MapClientEndpoints();
app.MapDigitalEndpoints();
app.MapOrderEndpoints();
app.MapInvoiceEndpoints();
app.MapBillingEndpoints();
app.MapBillingDocumentEndpoints();
app.MapDriverEndpoints();
app.MapAdminEndpoints();
app.MapBookingAvailabilityEndpoints();
app.MapPrivacyEndpoints();
app.MapEnquiryEndpoints();

// --- 4. Database preparation ----------------------------------------------
await InitializeDatabaseAsync(app);

app.Run();

return;

/// <summary>Reads one configuration section into a typed object, failing when it is missing.</summary>
// Hosts such as Render provide postgres://user:pass@host:port/db; Npgsql expects key=value pairs.
static string NormalizePostgresConnectionString(string value)
{
    if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        return value;

    var uri = new Uri(value);
    var credentials = uri.UserInfo.Split(':', 2);
    return new Npgsql.NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.IsDefaultPort || uri.Port < 0 ? 5432 : uri.Port,
        Database = uri.AbsolutePath.Trim('/'),
        Username = Uri.UnescapeDataString(credentials[0]),
        Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : null,
        SslMode = Npgsql.SslMode.Prefer
    }.ConnectionString;
}

static T ReadOptions<T>(IConfiguration configuration, string sectionName)
    where T : class, new()
{
    var section = configuration.GetSection(sectionName);
    if (!section.Exists())
    {
        throw new InvalidOperationException($"Configuration section '{sectionName}' is missing.");
    }

    return section.Get<T>() ??
           throw new InvalidOperationException($"Configuration section '{sectionName}' is invalid.");
}

/// <summary>Applies pending migrations and seeds development data.</summary>
static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();

    var options = scope.ServiceProvider.GetRequiredService<DatabaseOptions>();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (options.ApplyMigrationsOnStartup)
    {
        await dbContext.Database.MigrateAsync();
    }

    await scope.ServiceProvider.GetRequiredService<DataSeeder>().SeedAsync();
    await scope.ServiceProvider.GetRequiredService<PricingSeeder>().SeedAsync();
}