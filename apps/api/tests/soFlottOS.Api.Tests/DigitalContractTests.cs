using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Pricing;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class DigitalContractTests
{
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly CurrentUser Admin = new(1, UserRole.Admin, "admin@example.com");
    private static SaveDigitalContractRequest Contract() => new(
        "DIG-1", "Integration", "ITServicesAgreement", ServiceType.ApiIntegration, 7,
        null, null, null, null, null, Start, null, null, null, "30 days",
        "TimeAndMaterials", "EUR", null, null, "Draft", null);

    [Fact]
    public async Task AssignedRatesAreFrozenAndValidatePartnerServiceAndPeriods()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        db.Context.Users.Add(new User { Id = 1, Email = Admin.Email, FullName = "Admin", PasswordHash = "hash", Role = UserRole.Admin });
        var profile = new PricingProfile { Name = "Digital", BusinessUnit = BusinessUnit.Digital, ServiceType = ServiceType.ApiIntegration,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100, Currency = "EUR", IsActive = true };
        var wrong = new PricingProfile { Name = "Express", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.ContractedRoute,
            Strategy = PricingStrategyType.FixedPrice, FixedPrice = 50, Currency = "EUR", IsActive = true };
        db.Context.PricingProfiles.AddRange(profile, wrong);
        await db.Context.SaveChangesAsync();
        var clock = new FixedEmailClock(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        var service = new DigitalContractService(db.Context, new PricingProfileService(db.Context, new PricingAuditService(db.Context)), clock);
        var contract = await service.Save(null, Contract(), Admin, default);
        await Assert.ThrowsAsync<ValidationException>(() => service.AssignRate(contract.Id, new(wrong.Id, Start, null), Admin, default));
        var assigned = await service.AssignRate(contract.Id, new(profile.Id, Start, null), Admin, default);
        var rate = Assert.Single(assigned.Rates);
        Assert.Equal(100m, rate.Snapshot.GetProperty("profile").GetProperty("fixedPrice").GetDecimal());
        await Assert.ThrowsAsync<ConflictException>(() => service.AssignRate(contract.Id, new(profile.Id, Start.AddDays(1), null), Admin, default));
        await Assert.ThrowsAsync<ConflictException>(() => service.Save(contract.Id, Contract() with { ServiceType = ServiceType.SoftwareDevelopment }, Admin, default));
        await Assert.ThrowsAsync<ConflictException>(() => service.Save(contract.Id, Contract() with { EndDate = Start.AddDays(30) }, Admin, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.CloseRate(contract.Id, rate.Id, new(Start.AddDays(-1)), Admin, default));
        var closed = await service.CloseRate(contract.Id, rate.Id, new(Start.AddDays(30)), Admin, default);
        Assert.Equal(Start.AddDays(30), Assert.Single(closed.Rates).EffectiveTo);
        profile.FixedPrice = 200;
        await db.Context.SaveChangesAsync();
        var next = await service.AssignRate(contract.Id, new(profile.Id, Start.AddDays(31), null), Admin, default);
        Assert.Equal(200m, next.Rates[1].Snapshot.GetProperty("profile").GetProperty("fixedPrice").GetDecimal());
        using var fresh = db.NewContext();
        var stored = await fresh.DigitalContractRates.SingleAsync(x => x.Id == rate.Id);
        Assert.Contains("\"fixedPrice\":100", stored.SnapshotJson);
        Assert.Equal(1, stored.PricingProfileVersion);
        Assert.Equal(Admin.UserId, stored.ApprovedByUserId);
    }

    [Fact]
    public async Task FrameworkRequiresSameContractingParty()
    {
        using var db = new EmailTestDatabase();
        db.Context.Clients.Add(EmailSamples.Order().Client);
        await db.Context.SaveChangesAsync();
        var service = new DigitalContractService(db.Context, new PricingProfileService(db.Context, new PricingAuditService(db.Context)), TimeProvider.System);
        var framework = await service.Save(null, Contract() with { ContractType = "FrameworkAgreement" }, Admin, default);
        var assignment = await service.Save(null, Contract() with { Reference = "DIG-2", ContractType = "Assignment", FrameworkId = framework.Id }, Admin, default);
        Assert.Equal(framework.Id, assignment.FrameworkId);
        await Assert.ThrowsAsync<ConflictException>(() => service.Save(framework.Id, Contract() with { ContractType = "Assignment" }, Admin, default));
    }
}
