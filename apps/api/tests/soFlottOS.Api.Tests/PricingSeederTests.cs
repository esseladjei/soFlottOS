using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Services.Pricing;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class PricingSeederTests
{
    [Theory]
    [InlineData(ServiceType.OnDemandDelivery, 100, 0.4545, 45.45)]
    [InlineData(ServiceType.ContractedRoute, 100, 0.4545, 45.45)]
    [InlineData(ServiceType.Subcontracting, 100, 0.4545, 45.45)]
    [InlineData(ServiceType.SoftwareDevelopment, 10, 7.5, 75)]
    public async Task SeededMonthlyOverhead_IsAllocatedAgainstAnnualVolume(
        ServiceType serviceType, int quantity, double unitCost, double total)
    {
        using var database = new EmailTestDatabase();
        await new PricingSeeder(database.Context, new PricingOptions(), NullLogger<PricingSeeder>.Instance).SeedAsync();
        database.Context.ChangeTracker.Clear();

        var profile = await database.Context.PricingProfiles
            .Include(p => p.CostProfile)!.ThenInclude(p => p!.Items).ThenInclude(i => i.CostItem)
            .Include(p => p.CostProfile)!.ThenInclude(p => p!.VehicleProfile)
            .Include(p => p.CostProfile)!.ThenInclude(p => p!.LabourProfile)
            .Include(p => p.Rates)
            .SingleAsync(p => p.ServiceType == serviceType);
        var quantities = serviceType == ServiceType.SoftwareDevelopment
            ? new PricingQuantities(Hours: quantity)
            : new PricingQuantities(Kilometres: quantity);

        var result = PricingCalculator.Calculate(new PricingRequest(serviceType, Quantities: quantities),
            profile, TaxTreatment.StandardGermanVat, 0.19m, new DateOnly(2026, 12, 1));

        var overhead = Assert.Single(result.CostLines, line =>
            line.Label.StartsWith(serviceType == ServiceType.SoftwareDevelopment ? "Digital overhead" : "Express overhead",
                StringComparison.Ordinal));
        Assert.Equal((decimal)unitCost, overhead.UnitCost);
        Assert.Equal((decimal)total, overhead.Total);
    }
}
