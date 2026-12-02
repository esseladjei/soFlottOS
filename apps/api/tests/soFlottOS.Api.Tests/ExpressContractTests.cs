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
    private static ExpressRateReviewService Reviews(EmailTestDatabase db) =>
        new(db.Context, new PricingProfileService(db.Context, new PricingAuditService(db.Context)), new PricingOptions());
    private static ExpressContractService Service(EmailTestDatabase db) =>
        new(db.Context, new PricingProfileService(db.Context, new PricingAuditService(db.Context)), Clock, Reviews(db));
    private static AddExpressRateRequest Unreviewed(int id, DateOnly date) =>
        new(id, date, null, new PricingQuantities(Routes: 1), "CustomerProposed", "", null);
    private static async Task<AddExpressRateRequest> Reviewed(EmailTestDatabase db, int contractId, int profileId, DateOnly date)
    {
        var request = new ReviewExpressRateRequest(profileId, date, null, new PricingQuantities(Routes: 1), "CustomerProposed");
        var review = await Reviews(db).ReviewAsync(contractId, request, default);
        return new(profileId, date, null, request.Quantities, request.PricingSource, review.ReviewToken, "Reviewed estimate");
    }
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
        var approvedRequest = await Reviewed(db, contract.Id, profile.Id, Today);
        await Assert.ThrowsAsync<ValidationException>(() => service.AddRateAsync(contract.Id, approvedRequest with { ApprovalReason = null }, Admin, default));
        var assigned = await service.AddRateAsync(contract.Id, approvedRequest, Admin, default);
        Assert.Equal(100m, Assert.Single(assigned.Rates).Profile.FixedPrice);
        Assert.Equal("CustomerProposed", assigned.Rates[0].PricingSource);
        Assert.Equal(100m, assigned.Rates[0].ReviewResult!.FinalNetSellingPrice);
        Assert.Equal(1m, assigned.Rates[0].ReviewQuantities!.Routes);
        Assert.Equal(Admin.UserId, assigned.Rates[0].ApprovedByUserId);
        await Assert.ThrowsAsync<ConflictException>(() => service.AddRateAsync(contract.Id, Unreviewed(profile.Id, Today.AddDays(1)), Admin, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.CloseRateAsync(contract.Id, assigned.Rates[0].Id, new(Today.AddDays(-1)), Admin, default));
        await service.CloseRateAsync(contract.Id, assigned.Rates[0].Id, new(Today.AddDays(30)), Admin, default);
        profile.FixedPrice = 125m;
        await db.Context.SaveChangesAsync();
        var nextRequest = await Reviewed(db, contract.Id, profile.Id, Today.AddDays(31));
        var next = await service.AddRateAsync(contract.Id, nextRequest, Admin, default);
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
        await contracts.AddRateAsync(contract.Id, await Reviewed(db, contract.Id, profile.Id, Today), Admin, default);
        var profiles = new PricingProfileService(db.Context, new PricingAuditService(db.Context));
        var request = new SavePricingProfileRequest("Rate", null, BusinessUnit.Express, ServiceType.ContractedRoute,
            null, null, PricingStrategyType.FixedPrice, null, null, 125m, null, null, false, null, null, []);

        var updated = await profiles.UpdateAsync(profile.Id, request, Admin, default);
        var stored = Assert.Single(await contracts.ListAsync(ServiceType.ContractedRoute, default));
        Assert.Equal(2, updated.Version);
        Assert.Equal(1, Assert.Single(stored.Rates).PricingProfileVersion);
        Assert.Equal(100m, stored.Rates[0].Profile.FixedPrice);
    }

    [Fact]
    public async Task ReviewsRejectChangedPricesAndInvalidEstimates()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        var profile = new PricingProfile { Name = "Rate", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.ContractedRoute,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100m, IsActive = true };
        db.Context.PricingProfiles.Add(profile);
        await db.Context.SaveChangesAsync();
        var contracts = Service(db);
        var contract = await contracts.SaveAsync(null, Contract(), Admin, default);
        var reviews = Reviews(db);
        await Assert.ThrowsAsync<ValidationException>(() => reviews.ReviewAsync(contract.Id, new(profile.Id, Today, null, new PricingQuantities(), "SoFlottProfile"), default));
        await Assert.ThrowsAsync<ValidationException>(() => reviews.ReviewAsync(contract.Id, new(profile.Id, Today, null, new PricingQuantities(Routes: -1), "SoFlottProfile"), default));
        var request = await Reviewed(db, contract.Id, profile.Id, Today);
        profile.FixedPrice = 120m;
        await db.Context.SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(() => contracts.AddRateAsync(contract.Id, request, Admin, default));
        Assert.Empty((await contracts.ListAsync(ServiceType.ContractedRoute, default))[0].Rates);
    }

    [Fact]
    public async Task ReviewChecksMarginAndPreservesTheApprovedEstimate()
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
        var reviewRequest = new ReviewExpressRateRequest(profile.Id, Today, null, new PricingQuantities(Routes: 1), "CustomerProposed");
        var review = await Reviews(db).ReviewAsync(contract.Id, reviewRequest, default);
        Assert.Equal(80m, review.Result.TotalEstimatedCost);
        Assert.Equal(20m, review.Result.ExpectedProfit);
        Assert.Equal(20m, review.Result.ExpectedMarginPercent);
        Assert.True(review.RequiresReason);
        var request = new AddExpressRateRequest(profile.Id, Today, null, reviewRequest.Quantities, reviewRequest.PricingSource, review.ReviewToken, "Strategic route");
        await contracts.AddRateAsync(contract.Id, request, Admin, default);
        item.Amount = 120m;
        await db.Context.SaveChangesAsync();
        var saved = Assert.Single((await contracts.ListAsync(ServiceType.ContractedRoute, default))[0].Rates);
        Assert.Equal(80m, saved.ReviewResult!.TotalEstimatedCost);
        Assert.Equal("Strategic route", saved.ApprovalReason);
        var later = await Reviews(db).ReviewAsync(contract.Id, reviewRequest with { EffectiveFrom = Today.AddDays(1) }, default);
        Assert.Equal(-20m, later.Result.ExpectedProfit);
        Assert.True(later.RequiresReason);
        item.Amount = 70m;
        await db.Context.SaveChangesAsync();
        var profitable = await Reviews(db).ReviewAsync(contract.Id, reviewRequest with { EffectiveFrom = Today.AddDays(1) }, default);
        Assert.Equal(30m, profitable.Result.ExpectedMarginPercent);
        Assert.False(profitable.RequiresReason);
    }
}
