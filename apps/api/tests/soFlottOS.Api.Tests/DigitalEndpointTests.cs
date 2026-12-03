using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using soFlottOS.Api.Endpoints;
using soFlottOS.Api.Services;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class DigitalEndpointTests
{
    [Fact]
    public async Task DigitalRoutesAreMappedAndRequireAdmin()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddAuthorization();
        builder.Services.AddScoped<DigitalOpportunityService>();
        builder.Services.AddScoped<DigitalContractService>();
        await using var app = builder.Build();
        app.MapDigitalEndpoints();
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(x => x.Endpoints).OfType<RouteEndpoint>().ToList();
        Assert.Contains(routes, x => x.RoutePattern.RawText == "/api/digital/opportunities");
        Assert.Contains(routes, x => x.RoutePattern.RawText == "/api/digital/contracts/{id:int}/rates");
        var authorization = app.Services.GetRequiredService<IAuthorizationService>();
        foreach (var route in routes)
        {
            var policy = Assert.IsType<AuthorizationPolicy>(route.Metadata.GetMetadata<AuthorizationPolicy>());
            foreach (var role in new[] { "Admin", "Client", "Driver" })
            {
                var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));
                Assert.Equal(role == "Admin", (await authorization.AuthorizeAsync(user, null, policy)).Succeeded);
            }
        }
    }
}
