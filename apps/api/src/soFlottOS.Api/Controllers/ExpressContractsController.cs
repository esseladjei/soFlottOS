using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Controllers;

[ApiController]
[Route("api/admin/express/contracts")]
[Authorize(Roles = Roles.Admin)]
public sealed class ExpressContractsController(ExpressContractService service, ExpressContractPricingService pricing) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ExpressContractResponse>>> List([FromQuery] ServiceType serviceType, CancellationToken ct) =>
        Ok(await service.ListAsync(serviceType, ct));

    [HttpPost]
    public async Task<ActionResult<ExpressContractResponse>> Create(SaveExpressContractRequest request, CancellationToken ct) =>
        Ok(await service.SaveAsync(null, request, User.GetCurrentUser(), ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ExpressContractResponse>> Update(int id, SaveExpressContractRequest request, CancellationToken ct) =>
        Ok(await service.SaveAsync(id, request, User.GetCurrentUser(), ct));

    [HttpPost("{id:int}/amendments")]
    public async Task<ActionResult<ExpressContractResponse>> AddAmendment(int id, AddExpressAmendmentRequest request, CancellationToken ct) =>
        Ok(await service.AddAmendmentAsync(id, request, User.GetCurrentUser(), ct));

    [HttpPost("{id:int}/rates")]
    public async Task<ActionResult<ExpressContractResponse>> AddRate(int id, AddExpressRateRequest request, CancellationToken ct) =>
        Ok(await service.AddRateAsync(id, request, User.GetCurrentUser(), ct));

    [HttpPost("{id:int}/rates/review")]
    public async Task<ActionResult<PricingResult>> ReviewRate(int id, ReviewExpressRateRequest request, CancellationToken ct) =>
        Ok(await pricing.ReviewAsync(id, request, ct));

    [HttpPost("{id:int}/calculate")]
    public async Task<ActionResult<ExpressContractCalculationResponse>> Calculate(int id, CalculateExpressContractRequest request, CancellationToken ct) =>
        Ok(await pricing.CalculateAsync(id, request, ct));

    [HttpPut("{id:int}/rates/{rateId:int}/end")]
    public async Task<ActionResult<ExpressContractResponse>> CloseRate(int id, int rateId, CloseExpressRateRequest request, CancellationToken ct) =>
        Ok(await service.CloseRateAsync(id, rateId, request, User.GetCurrentUser(), ct));
}
