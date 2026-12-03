using soFlottOS.Api.Common;
using soFlottOS.Api.Services;

namespace soFlottOS.Api.Endpoints;

public static class DigitalEndpoints
{
    public static IEndpointRouteBuilder MapDigitalEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/digital").WithTags("Digital")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
        group.MapGet("/opportunities", async (DigitalOpportunityService service, CancellationToken ct) =>
            Results.Ok(await service.List(ct)));
        group.MapGet("/opportunities/{id:int}", async (int id, DigitalOpportunityService service, CancellationToken ct) =>
            Results.Ok(await service.Get(id, ct)));
        group.MapPost("/opportunities", async (SaveDigitalOpportunityRequest request, DigitalOpportunityService service, CancellationToken ct) =>
        {
            var result = await service.Create(request, ct);
            return Results.Created($"/api/digital/opportunities/{result.Id}", result);
        });
        group.MapPut("/opportunities/{id:int}", async (int id, SaveDigitalOpportunityRequest request, DigitalOpportunityService service, CancellationToken ct) =>
            Results.Ok(await service.Update(id, request, ct)));
        group.MapGet("/contracts", async (DigitalContractService service, CancellationToken ct) =>
            Results.Ok(await service.List(ct)));
        group.MapPost("/contracts", async (SaveDigitalContractRequest request, DigitalContractService service, HttpContext context, CancellationToken ct) =>
            Results.Ok(await service.Save(null, request, context.User.GetCurrentUser(), ct)));
        group.MapPut("/contracts/{id:int}", async (int id, SaveDigitalContractRequest request, DigitalContractService service, HttpContext context, CancellationToken ct) =>
            Results.Ok(await service.Save(id, request, context.User.GetCurrentUser(), ct)));
        group.MapPost("/contracts/{id:int}/rates", async (int id, AssignDigitalRateRequest request, DigitalContractService service, HttpContext context, CancellationToken ct) =>
            Results.Ok(await service.AssignRate(id, request, context.User.GetCurrentUser(), ct)));
        group.MapPut("/contracts/{id:int}/rates/{rateId:int}/end", async (int id, int rateId, CloseDigitalRateRequest request, DigitalContractService service, HttpContext context, CancellationToken ct) =>
            Results.Ok(await service.CloseRate(id, rateId, request, context.User.GetCurrentUser(), ct)));
        return endpoints;
    }
}
