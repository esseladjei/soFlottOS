using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Controllers;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Dtos.Pricing;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Pricing;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class ExpressContractTests
{
    private static readonly CurrentUser Admin = new(1, UserRole.Admin, "admin@example.com");
    private static readonly DateOnly Today = new(2026, 12, 2);
    private static readonly TimeProvider Clock = new FixedEmailClock(new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero));
    private static ExpressContractPricingService Pricing(EmailTestDatabase db) =>
        new(db.Context, new PricingProfileService(db.Context, new PricingAuditService(db.Context)), new PricingOptions());
    private static ExpressContractService Service(EmailTestDatabase db) =>
        new(db.Context, Clock, Pricing(db));
    private static AddExpressRateRequest Unreviewed(int id, DateOnly date) =>
        new(id, date, null);
    private static SaveExpressContractRequest Contract(ServiceType type = ServiceType.ContractedRoute) =>
        new("EXP-2026-001", 7, type, "Service agreement", "Morning route", null, Today, null, null, null,
            "30 days", "Monthly", "Draft", "EXP/001", "Cabinet A", null);

    [Fact]
    public void ContractEndpointsAreRestrictedToAdmins()
    {
        var attribute = Assert.Single(typeof(ExpressContractsController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.Equal(Roles.Admin, ((AuthorizeAttribute)attribute).Roles);
    }

    [Fact]
    public async Task ContractsReusePartnerAndKeepServiceCategoriesSeparate()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        await db.Context.SaveChangesAsync();
        var service = Service(db);
        var first = await service.SaveAsync(null, Contract(), Admin, default);
        var second = await service.SaveAsync(null, Contract(ServiceType.Subcontracting) with { Reference = "EXP-SUB-001" }, Admin, default);
        Assert.Equal(first.ClientId, second.ClientId);
        Assert.Equal("Cabinet A", first.StorageLocation);
        Assert.Single(await service.ListAsync(ServiceType.ContractedRoute, default));
        Assert.Single(await service.ListAsync(ServiceType.Subcontracting, default));
        Assert.Equal(2, await db.Context.PricingAuditEntries.CountAsync());
        await Assert.ThrowsAsync<ConflictException>(() => service.SaveAsync(null, Contract(), Admin, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.SaveAsync(null, Contract(ServiceType.SoftwareDevelopment), Admin, default));
    }

    [Fact]
    public async Task B2BDeliveriesUseBookingsAndExistingAccidentalContractsRemainReadable()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        db.Context.ExpressContracts.Add(new ExpressContract
        {
            Reference = "LEGACY", ClientId = 7, ServiceType = ServiceType.OnDemandDelivery,
            Title = "Legacy", AgreementType = "Legacy", StartDate = Today
        });
        await db.Context.SaveChangesAsync();
        var service = Service(db);
        var legacy = Assert.Single(await service.ListAsync(ServiceType.OnDemandDelivery, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.SaveAsync(null, Contract(ServiceType.OnDemandDelivery), Admin, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.SaveAsync(legacy.Id, Contract(ServiceType.OnDemandDelivery), Admin, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.AddAmendmentAsync(legacy.Id, new("AMD", "Change", Today, null, null), Admin, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.AddRateAsync(legacy.Id, Unreviewed(1, Today), Admin, default));
        Assert.Equal(1, await db.Context.ExpressContracts.CountAsync());
    }

    [Fact]
    public async Task ContractRatesCaptureProfileAndRejectInvalidPeriodsAndPartners()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var profile = new PricingProfile { Name = "Route price", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.ContractedRoute,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100m, IsActive = true };
        var wrong = new PricingProfile { Name = "Other service", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.Subcontracting,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 50m, IsActive = true };
        db.Context.PricingProfiles.AddRange(profile, wrong);
        await db.Context.SaveChangesAsync();
        var service = Service(db);
        var contract = await service.SaveAsync(null, Contract(), Admin, default);
        await Assert.ThrowsAsync<ValidationException>(() => service.AddRateAsync(contract.Id, Unreviewed(wrong.Id, Today), Admin, default));
        var assigned = await service.AddRateAsync(contract.Id, Unreviewed(profile.Id, Today), Admin, default);
        Assert.Equal(100m, Assert.Single(assigned.Rates).Profile.FixedPrice);
        Assert.Equal("SoFlottProfile", assigned.Rates[0].PricingSource);
        Assert.Null(assigned.Rates[0].ReviewResult);
        Assert.True(assigned.Rates[0].HasCalculationSnapshot);
        Assert.Equal(Admin.UserId, assigned.Rates[0].ApprovedByUserId);
        await Assert.ThrowsAsync<ConflictException>(() => service.AddRateAsync(contract.Id, Unreviewed(profile.Id, Today.AddDays(1)), Admin, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.CloseRateAsync(contract.Id, assigned.Rates[0].Id, new(Today.AddDays(-1)), Admin, default));
        await service.CloseRateAsync(contract.Id, assigned.Rates[0].Id, new(Today.AddDays(30)), Admin, default);
        profile.FixedPrice = 125m;
        await db.Context.SaveChangesAsync();
        var next = await service.AddRateAsync(contract.Id, Unreviewed(profile.Id, Today.AddDays(31)), Admin, default);
        Assert.Equal(100m, next.Rates[0].Profile.FixedPrice);
        Assert.Equal(125m, next.Rates[1].Profile.FixedPrice);
        await Assert.ThrowsAsync<ConflictException>(() => service.SaveAsync(contract.Id, Contract() with { ServiceType = ServiceType.Subcontracting }, Admin, default));
    }

    [Fact]
    public async Task AmendmentsAreRecordedWithPhysicalReferenceAndAudit()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        await db.Context.SaveChangesAsync();
        var service = Service(db);
        var contract = await service.SaveAsync(null, Contract(), Admin, default);
        var updated = await service.AddAmendmentAsync(contract.Id, new("AMD-1", "Change route", Today, Today, "Folder 2"), Admin, default);
        Assert.Equal("Folder 2", Assert.Single(updated.Amendments).PhysicalReference);
        await Assert.ThrowsAsync<ConflictException>(() => service.AddAmendmentAsync(contract.Id, new("AMD-1", "Duplicate", Today, null, null), Admin, default));
        Assert.Equal(2, await db.Context.PricingAuditEntries.CountAsync());
    }

    [Fact]
    public async Task EditingAssignedProfileCreatesNewVersionButPreservesContractSnapshot()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var profile = new PricingProfile { Name = "Rate", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.ContractedRoute,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100m, IsActive = true };
        db.Context.PricingProfiles.Add(profile);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract(), Admin, default);
        await contracts.AddRateAsync(contract.Id, Unreviewed(profile.Id, Today), Admin, default);
        var profiles = new PricingProfileService(db.Context, new PricingAuditService(db.Context));
        var request = new SavePricingProfileRequest("Rate", null, BusinessUnit.Express, ServiceType.ContractedRoute,
            null, null, PricingStrategyType.FixedPrice, null, null, 125m, null, null, false, null, null, []);

        var updated = await profiles.UpdateAsync(profile.Id, request, Admin, default);
        var stored = Assert.Single(await contracts.ListAsync(ServiceType.ContractedRoute, default));
        Assert.Equal(2, updated.Version);
        Assert.Equal(1, Assert.Single(stored.Rates).PricingProfileVersion);
        Assert.Equal(100m, stored.Rates[0].Profile.FixedPrice);
        var calculated = await Pricing(db).CalculateAsync(contract.Id, new(Today, new PricingQuantities(Routes: 1)), default);
        Assert.Equal(100m, calculated.Result.FinalNetSellingPrice);
        Assert.Equal(1, calculated.Result.PricingProfileVersion);
    }

    [Fact]
    public async Task OptionalReviewRejectsInvalidQuantitiesAndDoesNotSavePricing()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var profile = new PricingProfile { Name = "Rate", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.ContractedRoute,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100m, IsActive = true };
        db.Context.PricingProfiles.Add(profile);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract(), Admin, default);
        var pricing = Pricing(db);
        var request = Unreviewed(profile.Id, Today);
        await Assert.ThrowsAsync<ValidationException>(() => pricing.ReviewAsync(contract.Id, new(request, new PricingQuantities(Routes: -1)), default));
        var result = await pricing.ReviewAsync(contract.Id, new(request, new PricingQuantities()), default);
        Assert.Equal(100m, result.FinalNetSellingPrice);
        Assert.Contains(result.Warnings, w => w.Contains("No cost profile"));
        Assert.Empty((await contracts.ListAsync(ServiceType.ContractedRoute, default))[0].Rates);
    }

    [Fact]
    public async Task OptionalReviewChecksMarginWithoutBlockingAssignment()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var costs = new CostProfile { Name = "Route costs", BusinessUnit = BusinessUnit.Express };
        var item = new CostItem { Name = "Driver", Category = new CostCategory { Name = "Staff" },
            CostType = CostType.Variable, Frequency = CostFrequency.PerRoute, AllocationMethod = AllocationMethod.PerRoute, Amount = 80m };
        costs.Items.Add(new CostProfileItem { CostItem = item });
        var profile = new PricingProfile { Name = "Partner rate", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.ContractedRoute,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100m, MinimumMarginPercent = 25m, CostProfile = costs, IsActive = true };
        db.Context.PricingProfiles.Add(profile);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract(), Admin, default);
        var request = Unreviewed(profile.Id, Today);
        var reviewRequest = new ReviewExpressRateRequest(request, new PricingQuantities(Routes: 1));
        var review = await Pricing(db).ReviewAsync(contract.Id, reviewRequest, default);
        Assert.Equal(80m, review.TotalEstimatedCost);
        Assert.Equal(20m, review.ExpectedProfit);
        Assert.Equal(20m, review.ExpectedMarginPercent);
        Assert.Contains(review.Warnings, w => w.Contains("below the minimum"));
        await contracts.AddRateAsync(contract.Id, request, Admin, default);
        item.Amount = 120m;
        await db.Context.SaveChangesAsync();
        var saved = await Pricing(db).CalculateAsync(contract.Id, new(Today, reviewRequest.Quantities), default);
        Assert.Equal(80m, saved.Result.TotalEstimatedCost);
        var later = await Pricing(db).ReviewAsync(contract.Id, reviewRequest, default);
        Assert.Equal(-20m, later.ExpectedProfit);
        item.Amount = 70m;
        await db.Context.SaveChangesAsync();
        var profitable = await Pricing(db).ReviewAsync(contract.Id, reviewRequest, default);
        Assert.Equal(30m, profitable.ExpectedMarginPercent);
        Assert.DoesNotContain(profitable.Warnings, w => w.Contains("below the minimum"));
    }

    [Theory]
    [InlineData(ServiceType.ContractedRoute)]
    [InlineData(ServiceType.Subcontracting)]
    public async Task CustomPricesStayContractSpecificAndUseExistingCalculator(ServiceType serviceType)
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        // An unrelated reusable profile and minimum must never affect a custom agreement.
        db.Context.PricingProfiles.Add(new PricingProfile { Name = "Default", IsDefault = true,
            ServiceType = serviceType, FixedPrice = 900m, MinimumPrice = 1000m, Strategy = PricingStrategyType.FixedPrice });
        await db.Context.SaveChangesAsync();
        var service = Service(db);
        var contract = await service.SaveAsync(null, Contract(serviceType), Admin, default);
        var request = new AddExpressRateRequest(null, Today, null, new("Partner agreement",
            [new("Daily route", PricingUnit.Day, 250m), new("Parcels after first ten", PricingUnit.Parcel, 5m, 10m)],
            Conditions: "Count only completed, accepted work."));
        var assigned = await service.AddRateAsync(contract.Id, request, Admin, default);
        var rate = Assert.Single(assigned.Rates);
        Assert.Null(rate.PricingProfileId);
        Assert.Null(rate.PricingProfileVersion);
        Assert.Null(rate.Profile.MinimumPrice);
        Assert.Equal("Custom", rate.PricingSource);
        Assert.Equal("Count only completed, accepted work.", rate.Profile.Description);
        Assert.Single(await db.Context.PricingProfiles.ToListAsync());
        db.Context.ChangeTracker.Clear();
        var result = await Pricing(db).CalculateAsync(contract.Id,
            new(Today, new PricingQuantities(Days: 2, Parcels: 13)), default);
        Assert.Equal(rate.Id, result.RateId);
        Assert.Equal(515m, result.Result.FinalNetSellingPrice);
        Assert.Equal(97.85m, result.Result.VatAmount);
        Assert.Null(result.Result.PricingProfileId);
        Assert.Contains(result.Result.Warnings, w => w.Contains("No cost profile"));
        Assert.Empty(await db.Context.Orders.ToListAsync());
        Assert.Empty(await db.Context.Invoices.ToListAsync());
    }

    [Theory]
    [InlineData(PricingStrategyType.CostPlus)]
    [InlineData(PricingStrategyType.TargetMargin)]
    public async Task SignedContractFreezesCostItemsVehicleLabourRiskAndFormula(PricingStrategyType strategy)
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var item = new CostItem { Name = "Handling", Category = new CostCategory { Name = "Operations" },
            CostType = CostType.Variable, Amount = 10m, Frequency = CostFrequency.PerRoute, AllocationMethod = AllocationMethod.PerRoute };
        var overhead = new CostItem { Name = "Office", Category = new CostCategory { Name = "Overhead" },
            CostType = CostType.Fixed, Amount = 1000m, Frequency = CostFrequency.Monthly,
            AllocationMethod = AllocationMethod.PerWorkingDay, AllocationDenominator = 240m };
        var vehicle = new VehicleProfile { Name = "Van", PurchasePrice = 20000m, ExpectedUsefulKilometres = 100000m,
            FuelConsumptionPer100Km = 10m, FuelPricePerLitre = 2m, AnnualInsurance = 2400m };
        var labour = new LabourProfile { Name = "Driver", AnnualGrossSalary = 40000m, EmployerContributionPercent = 20m };
        var costs = new CostProfile { Name = "Route", VehicleProfile = vehicle, LabourProfile = labour,
            RiskAllowanceMethod = RiskAllowanceMethod.FixedAmount, RiskAllowanceValue = 5m };
        costs.Items.Add(new CostProfileItem { CostItem = item });
        costs.Items.Add(new CostProfileItem { CostItem = overhead });
        var profile = new PricingProfile { Name = "Cost-based", ServiceType = ServiceType.ContractedRoute,
            CostProfile = costs, Strategy = strategy, MarkupPercent = 25m, TargetMarginPercent = 20m };
        db.Context.PricingProfiles.Add(profile);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract() with { ContractDate = Today, Status = "Active" }, Admin, default);
        await contracts.AddRateAsync(contract.Id, Unreviewed(profile.Id, Today), Admin, default);
        var calculation = new CalculateExpressContractRequest(Today, new PricingQuantities(Kilometres: 20, Hours: 2, Days: 1, Routes: 1));
        var original = (await Pricing(db).CalculateAsync(contract.Id, calculation, default)).Result;
        Assert.True(original.VehicleCosts > 0);
        Assert.True(original.LabourCosts > 0);
        Assert.Equal(10m, original.DirectCosts);
        Assert.Equal(50m, original.AllocatedOverhead);
        Assert.Equal(5m, original.RiskAllowance);
        profile.MarkupPercent = 300m;
        profile.TargetMarginPercent = 70m;
        profile.IsActive = false;
        costs.RiskAllowanceValue = 500m;
        costs.Version++;
        item.Amount = 900m;
        item.IsActive = false;
        overhead.Amount = 5000m;
        overhead.AllocationDenominator = 100m;
        vehicle.PurchasePrice = 90000m;
        vehicle.FuelPricePerLitre = 9m;
        labour.AnnualGrossSalary = 100000m;
        await db.Context.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var frozen = (await Pricing(db).CalculateAsync(contract.Id, calculation, default)).Result;
        Assert.Equal(original.FinalNetSellingPrice, frozen.FinalNetSellingPrice);
        Assert.Equal(original.TotalEstimatedCost, frozen.TotalEstimatedCost);
        Assert.Equal(original.DirectCosts, frozen.DirectCosts);
        Assert.Equal(original.AllocatedOverhead, frozen.AllocatedOverhead);
        Assert.Equal(original.VehicleCosts, frozen.VehicleCosts);
        Assert.Equal(original.LabourCosts, frozen.LabourCosts);
        Assert.Equal(original.RiskAllowance, frozen.RiskAllowance);
        Assert.Equal(original.CostProfileVersion, frozen.CostProfileVersion);
        Assert.Equal(original.CostLines.ToArray(), frozen.CostLines.ToArray());
    }

    [Fact]
    public async Task CustomCostProfileOnlyAffectsProfitAndRemainsFrozen()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var item = new CostItem { Name = "Staff", Category = new CostCategory { Name = "Staff" },
            Amount = 300m, Frequency = CostFrequency.PerRoute, AllocationMethod = AllocationMethod.PerRoute };
        var costs = new CostProfile { Name = "Route costs" };
        costs.Items.Add(new CostProfileItem { CostItem = item });
        db.Context.CostProfiles.Add(costs);
        await db.Context.SaveChangesAsync();
        var contract = await Service(db).SaveAsync(null, Contract(), Admin, default);
        await Service(db).AddRateAsync(contract.Id, new(null, Today, null,
            new("Agreed", [new("Route", PricingUnit.Route, 250m)], costs.Id)), Admin, default);
        var request = new CalculateExpressContractRequest(Today, new PricingQuantities(Routes: 1));
        item.Amount = 10m;
        await db.Context.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var result = (await Pricing(db).CalculateAsync(contract.Id, request, default)).Result;
        Assert.Equal(250m, result.FinalNetSellingPrice);
        Assert.Equal(300m, result.TotalEstimatedCost);
        Assert.Equal(-50m, result.ExpectedProfit);
        Assert.Contains(result.Warnings, w => w.Contains("would make a loss"));
    }

    [Fact]
    public async Task CalculationResolvesEffectiveDatedAgreementAndRejectsMissingHistory()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract(), Admin, default);
        var first = await contracts.AddRateAsync(contract.Id, new(null, Today, Today.AddDays(30),
            new("First", [new("Route", PricingUnit.Route, 100m)])), Admin, default);
        await contracts.AddRateAsync(contract.Id, new(null, Today.AddDays(31), null,
            new("Renewed", [new("Route", PricingUnit.Route, 120m)])), Admin, default);
        var quantities = new PricingQuantities(Routes: 2);
        var pricing = Pricing(db);
        Assert.Equal(200m, (await pricing.CalculateAsync(contract.Id, new(Today.AddDays(30), quantities), default)).Result.FinalNetSellingPrice);
        Assert.Equal(240m, (await pricing.CalculateAsync(contract.Id, new(Today.AddDays(31), quantities), default)).Result.FinalNetSellingPrice);
        await Assert.ThrowsAsync<ValidationException>(() => pricing.CalculateAsync(contract.Id, new(Today.AddDays(-1), quantities), default));
        var old = await db.Context.ExpressContractRates.FindAsync(first.Rates[0].Id);
        old!.CalculationSnapshotJson = null;
        await db.Context.SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(() => pricing.CalculateAsync(contract.Id, new(Today, quantities), default));
        Assert.Equal(100m, (await contracts.ListAsync(ServiceType.ContractedRoute, default))[0].Rates[0].Profile.Rates[0].Rate);
    }

    [Fact]
    public async Task RejectsAmbiguousOrInvalidCustomPricesAndInvalidUnits()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract(), Admin, default);
        CustomExpressPricingRequest valid = new("Agreed", [new("Route", PricingUnit.Route, 100m)]);
        AddExpressRateRequest[] invalid =
        [
            new(null, Today, null),
            new(1, Today, null, valid),
            new(null, Today, null, valid with { Name = "" }),
            new(null, Today, null, valid with { Rates = [] }),
            new(null, Today, null, valid with { Rates = [new("Negative", PricingUnit.Route, -10m)] }),
            new(null, Today, null, valid with { Rates = [new("Bad unit", (PricingUnit)999, 10m)] }),
            new(null, Today, null, valid with { Rates = [new("Invalid", PricingUnit.Route, 10m, -1m)] }),
            new(null, Today, null, valid with { CostProfileId = 999 }),
            new(null, Today, Today.AddDays(-1), valid)
        ];
        foreach (var request in invalid)
            await Assert.ThrowsAsync<ValidationException>(() => contracts.AddRateAsync(contract.Id, request, Admin, default));
        Assert.Empty(await db.Context.ExpressContractRates.ToListAsync());
    }

    [Fact]
    public async Task ReusableRateCardAndMinimumRemainFrozenAfterRateChanges()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var profile = new PricingProfile { Name = "Route", ServiceType = ServiceType.ContractedRoute,
            Strategy = PricingStrategyType.RateCard, MinimumPrice = 100m };
        var line = new PricingProfileRate { Label = "Route", Unit = PricingUnit.Route, Rate = 80m };
        profile.Rates.Add(line);
        db.Context.PricingProfiles.Add(profile);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract(), Admin, default);
        await contracts.AddRateAsync(contract.Id, Unreviewed(profile.Id, Today), Admin, default);
        line.Rate = 150m;
        profile.MinimumPrice = 250m;
        await db.Context.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var pricing = Pricing(db);
        Assert.Equal(100m, (await pricing.CalculateAsync(contract.Id, new(Today, new PricingQuantities(Routes: 1)), default)).Result.FinalNetSellingPrice);
        Assert.Equal(160m, (await pricing.CalculateAsync(contract.Id, new(Today, new PricingQuantities(Routes: 2)), default)).Result.FinalNetSellingPrice);
    }

    [Fact]
    public async Task LegacyReviewHistoryRemainsReadableWithoutBackfillingCosts()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var profile = new PricingProfile { Name = "Legacy", ServiceType = ServiceType.ContractedRoute,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100m };
        db.Context.PricingProfiles.Add(profile);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract(), Admin, default);
        var review = await Pricing(db).ReviewAsync(contract.Id, new(Unreviewed(profile.Id, Today), new PricingQuantities(Routes: 1)), default);
        var assigned = await contracts.AddRateAsync(contract.Id, Unreviewed(profile.Id, Today), Admin, default);
        var rate = await db.Context.ExpressContractRates.FindAsync(assigned.Rates[0].Id);
        var json = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        json.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        rate!.CalculationSnapshotJson = null;
        rate.ReviewInputJson = System.Text.Json.JsonSerializer.Serialize(new PricingQuantities(Routes: 1), json);
        rate.ReviewResultJson = System.Text.Json.JsonSerializer.Serialize(review, json);
        rate.ApprovalReason = "Legacy approval";
        rate.PricingSource = "CustomerProposed";
        profile.FixedPrice = 200m;
        await db.Context.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();
        var saved = Assert.Single((await contracts.ListAsync(ServiceType.ContractedRoute, default))[0].Rates);
        Assert.Equal(100m, saved.Profile.FixedPrice);
        Assert.Equal(100m, saved.ReviewResult!.FinalNetSellingPrice);
        Assert.Equal(1m, saved.ReviewQuantities!.Routes);
        Assert.Equal("Legacy approval", saved.ApprovalReason);
        Assert.Equal("CustomerProposed", saved.PricingSource);
        Assert.False(saved.HasCalculationSnapshot);
        await Assert.ThrowsAsync<ConflictException>(() => Pricing(db).CalculateAsync(contract.Id, new(Today, new PricingQuantities()), default));
    }
}
