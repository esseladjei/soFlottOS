using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Dtos.Pricing;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Endpoints;

/// <summary>Maps admin operations and pricing-management routes.</summary>
public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var adminRoutes = endpoints.MapGroup("/api/admin")
            .WithTags("Admin")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        adminRoutes.MapGet("/dashboard", async (IAdminService service, CancellationToken ct) =>
            Results.Ok(await service.GetDashboardAsync(ct)));

        adminRoutes.MapGet("/drivers", async (IDriverService service, CancellationToken ct) =>
            Results.Ok(await service.ListDriversAsync(ct)));

        adminRoutes.MapPost("/drivers", async (
            RegisterDriverRequest request,
            IAuthService authService,
            IDriverService driverService,
            CancellationToken ct) =>
        {
            var response = await authService.RegisterDriverAsync(request, ct);
            var driver = await driverService.GetProfileAsync(response.UserId, ct);
            return Results.Created("/api/admin/drivers", driver);
        }).ProducesProblem(StatusCodes.Status409Conflict);

        MapPricingEndpoints(endpoints);
        return endpoints;
    }

    private static void MapPricingEndpoints(IEndpointRouteBuilder endpoints)
    {
        var pricingRoutes = endpoints.MapGroup("/api/admin/pricing")
            .WithTags("Pricing")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        pricingRoutes.MapGet("/overview", async (IPricingCalculationService service, CancellationToken ct) =>
            Results.Ok(await service.GetOverviewAsync(ct)));
        pricingRoutes.MapGet("/reference", async (IPricingCalculationService service, CancellationToken ct) =>
            Results.Ok(await service.GetReferenceAsync(ct)));

        pricingRoutes.MapGet("/cost-categories", async (ICostConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.ListCategoriesAsync(ct)));
        pricingRoutes.MapPost("/cost-categories", async (
            SaveCostCategoryRequest request,
            HttpContext httpContext,
            ICostConfigurationService service,
            CancellationToken ct) =>
        {
            var created = await service.CreateCategoryAsync(request, httpContext.User.GetCurrentUser(), ct);
            return Results.Created($"/api/admin/pricing/cost-categories/{created.Id}", created);
        });
        pricingRoutes.MapPut("/cost-categories/{id:int}", async (
                int id,
                SaveCostCategoryRequest request,
                HttpContext httpContext,
                ICostConfigurationService service,
                CancellationToken ct) =>
            Results.Ok(await service.UpdateCategoryAsync(
                id, request, httpContext.User.GetCurrentUser(), ct)));

        pricingRoutes.MapGet("/cost-items", async (ICostConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.ListItemsAsync(ct)));
        pricingRoutes.MapPost("/cost-items", async (
            SaveCostItemRequest request,
            HttpContext httpContext,
            ICostConfigurationService service,
            CancellationToken ct) =>
        {
            var created = await service.CreateItemAsync(request, httpContext.User.GetCurrentUser(), ct);
            return Results.Created($"/api/admin/pricing/cost-items/{created.Id}", created);
        });
        pricingRoutes.MapPut("/cost-items/{id:int}", async (
                int id,
                SaveCostItemRequest request,
                HttpContext httpContext,
                ICostConfigurationService service,
                CancellationToken ct) =>
            Results.Ok(await service.UpdateItemAsync(
                id, request, httpContext.User.GetCurrentUser(), ct)));

        pricingRoutes.MapGet("/vehicle-profiles", async (ICostConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.ListVehiclesAsync(ct)));
        pricingRoutes.MapPost("/vehicle-profiles", async (
            SaveVehicleProfileRequest request,
            HttpContext httpContext,
            ICostConfigurationService service,
            CancellationToken ct) =>
        {
            var created = await service.CreateVehicleAsync(request, httpContext.User.GetCurrentUser(), ct);
            return Results.Created($"/api/admin/pricing/vehicle-profiles/{created.Id}", created);
        });
        pricingRoutes.MapPut("/vehicle-profiles/{id:int}", async (
                int id,
                SaveVehicleProfileRequest request,
                HttpContext httpContext,
                ICostConfigurationService service,
                CancellationToken ct) =>
            Results.Ok(await service.UpdateVehicleAsync(
                id, request, httpContext.User.GetCurrentUser(), ct)));

        pricingRoutes.MapGet("/labour-profiles", async (ICostConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.ListLabourAsync(ct)));
        pricingRoutes.MapPost("/labour-profiles", async (
            SaveLabourProfileRequest request,
            HttpContext httpContext,
            ICostConfigurationService service,
            CancellationToken ct) =>
        {
            var created = await service.CreateLabourAsync(request, httpContext.User.GetCurrentUser(), ct);
            return Results.Created($"/api/admin/pricing/labour-profiles/{created.Id}", created);
        });
        pricingRoutes.MapPut("/labour-profiles/{id:int}", async (
                int id,
                SaveLabourProfileRequest request,
                HttpContext httpContext,
                ICostConfigurationService service,
                CancellationToken ct) =>
            Results.Ok(await service.UpdateLabourAsync(
                id, request, httpContext.User.GetCurrentUser(), ct)));

        pricingRoutes.MapGet("/cost-profiles", async (ICostConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.ListCostProfilesAsync(ct)));
        pricingRoutes.MapPost("/cost-profiles", async (
            SaveCostProfileRequest request,
            HttpContext httpContext,
            ICostConfigurationService service,
            CancellationToken ct) =>
        {
            var created = await service.CreateCostProfileAsync(request, httpContext.User.GetCurrentUser(), ct);
            return Results.Created($"/api/admin/pricing/cost-profiles/{created.Id}", created);
        });
        pricingRoutes.MapPut("/cost-profiles/{id:int}", async (
                int id,
                SaveCostProfileRequest request,
                HttpContext httpContext,
                ICostConfigurationService service,
                CancellationToken ct) =>
            Results.Ok(await service.UpdateCostProfileAsync(
                id, request, httpContext.User.GetCurrentUser(), ct)));

        pricingRoutes.MapGet("/profiles", async (IPricingProfileService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(ct)));
        pricingRoutes.MapGet("/profiles/{id:int}", async (
                int id,
                IPricingProfileService service,
                CancellationToken ct) =>
            Results.Ok(await service.GetAsync(id, ct)));
        pricingRoutes.MapPost("/profiles", async (
            SavePricingProfileRequest request,
            HttpContext httpContext,
            IPricingProfileService service,
            CancellationToken ct) =>
        {
            var created = await service.CreateAsync(request, httpContext.User.GetCurrentUser(), ct);
            return Results.Created($"/api/admin/pricing/profiles/{created.Id}", created);
        });
        pricingRoutes.MapPut("/profiles/{id:int}", async (
                int id,
                SavePricingProfileRequest request,
                HttpContext httpContext,
                IPricingProfileService service,
                CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(
                id, request, httpContext.User.GetCurrentUser(), ct)));

        pricingRoutes.MapPost("/calculate", async (
                CalculatePriceRequest request,
                HttpContext httpContext,
                IPricingCalculationService service,
                CancellationToken ct) =>
            Results.Ok(await service.CalculateAsync(request, httpContext.User.GetCurrentUser(), ct)));
        pricingRoutes.MapPost("/simulate", async (
                CalculatePriceRequest request,
                HttpContext httpContext,
                IPricingCalculationService service,
                CancellationToken ct) =>
            Results.Ok(await service.SimulateAsync(request, httpContext.User.GetCurrentUser(), ct)));
        pricingRoutes.MapGet("/calculations", async (
                CancellationToken ct,
                IPricingCalculationService service,
                bool? simulations,
                int take = 50) =>
            Results.Ok(await service.ListAsync(simulations, take, ct)));
        pricingRoutes.MapGet("/calculations/{id:int}", async (
                int id,
                IPricingCalculationService service,
                CancellationToken ct) =>
            Results.Ok(await service.GetAsync(id, ct)));
        pricingRoutes.MapGet("/audit", async (
                CancellationToken ct,
                IPricingAuditService service,
                int take = 100) =>
            Results.Ok(await service.ListAsync(take, ct)));
    }
}