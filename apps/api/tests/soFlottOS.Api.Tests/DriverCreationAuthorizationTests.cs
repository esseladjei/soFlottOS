using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using soFlottOS.Api.Endpoints;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Pricing;
using soFlottOS.Api.Services.Email;
using soFlottOS.Api.Services.Security;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class DriverCreationAuthorizationTests
{
    [Fact]
    public async Task DriverCreationRequiresAdminAndNoPublicDriverRegistrationExists()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddAuthorization();
        builder.Services.AddScoped<IAdminService>(_ => null!);
        builder.Services.AddScoped<IDriverService>(_ => null!);
        builder.Services.AddScoped<IAuthService>(_ => null!);
        builder.Services.AddScoped<ICostConfigurationService>(_ => null!);
        builder.Services.AddScoped<IPricingProfileService>(_ => null!);
        builder.Services.AddScoped<IPricingCalculationService>(_ => null!);
        builder.Services.AddScoped<IPricingAuditService>(_ => null!);
        builder.Services.AddScoped<PasswordResetService>(_ => null!);
        builder.Services.AddScoped<ITurnstileVerifier>(_ => null!);
        await using var app = builder.Build();
        app.MapAdminEndpoints();
        app.MapAuthEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints).OfType<RouteEndpoint>().ToArray();
        var createDriver = Assert.Single(endpoints, endpoint =>
            endpoint.RoutePattern.RawText == "/api/admin/drivers" &&
            endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("POST") == true);
        var requiredRoles = createDriver.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
            .SelectMany(policy => policy.Requirements.OfType<RolesAuthorizationRequirement>())
            .SelectMany(requirement => requirement.AllowedRoles)
            .Distinct()
            .ToArray();
        Assert.Equal(["Admin"], requiredRoles);
        Assert.DoesNotContain(endpoints, endpoint =>
            endpoint.RoutePattern.RawText?.Contains("/register/driver", StringComparison.OrdinalIgnoreCase) == true);

        var services = new ServiceCollection().AddLogging().AddAuthorization().BuildServiceProvider();
        var policy = AuthorizationPolicy.Combine(
            createDriver.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
        var authorization = services.GetRequiredService<IAuthorizationService>();
        foreach (var role in new[] { "Admin", "Client", "Driver" })
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Role, role)], "test"));
            var result = await authorization.AuthorizeAsync(user, null, policy);
            Assert.Equal(role == "Admin", result.Succeeded);
        }

        Assert.False((await authorization.AuthorizeAsync(new ClaimsPrincipal(), null, policy)).Succeeded);
    }
}