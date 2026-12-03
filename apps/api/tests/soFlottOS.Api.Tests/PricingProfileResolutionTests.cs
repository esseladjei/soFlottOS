using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Services.Pricing;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class PricingProfileResolutionTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    [Fact]
    public async Task Resolve_UsesClientServiceThenClientUnitThenGeneralProfiles()
    {
        using var database = new EmailTestDatabase();
        database.Context.Clients.Add(EmailSamples.Order().Client);
        var clientService = Profile("Client service", BusinessUnit.Express, ServiceType.OnDemandDelivery, 7);
        var clientUnit = Profile("Client unit", BusinessUnit.Express, null, 7);
        var generalService = Profile("General service", BusinessUnit.Express, ServiceType.OnDemandDelivery);
        generalService.IsDefault = true;
        var generalUnit = Profile("General unit", BusinessUnit.Express, null);
        generalUnit.IsDefault = true;
        database.Context.PricingProfiles.AddRange(clientService, clientUnit, generalService, generalUnit);
        await database.Context.SaveChangesAsync();
        var resolver = new PricingProfileService(database.Context, new PricingAuditService(database.Context));

        async Task<int?> Resolve(int? clientId = 7) =>
            (await resolver.ResolveAsync(ServiceType.OnDemandDelivery, clientId, null, Today, CancellationToken.None))?.Id;

        Assert.Equal(clientService.Id, await Resolve());
        clientService.IsActive = false;
        await database.Context.SaveChangesAsync();
        Assert.Equal(clientUnit.Id, await Resolve());
        Assert.Equal(generalService.Id, await Resolve(null));
        Assert.Equal(generalService.Id, await Resolve(999));
        clientUnit.EffectiveTo = Today.AddDays(-1);
        await database.Context.SaveChangesAsync();
        Assert.Equal(generalService.Id, await Resolve());
        generalService.IsActive = false;
        await database.Context.SaveChangesAsync();
        Assert.Equal(generalUnit.Id, await Resolve());
    }

    [Fact]
    public async Task Resolve_ClientUnitMustMatchAndBeEffective_ExplicitSelectionIsUnchanged()
    {
        using var database = new EmailTestDatabase();
        database.Context.Clients.Add(EmailSamples.Order().Client);
        var otherUnit = Profile("Digital", BusinessUnit.Digital, null, 7);
        var future = Profile("Future", BusinessUnit.Express, null, 7);
        future.EffectiveFrom = Today.AddDays(1);
        var current = Profile("Current", BusinessUnit.Express, null, 7);
        current.EffectiveFrom = Today;
        current.EffectiveTo = Today;
        var general = Profile("General", BusinessUnit.Express, ServiceType.OnDemandDelivery);
        database.Context.PricingProfiles.AddRange(otherUnit, future, current, general);
        await database.Context.SaveChangesAsync();
        var resolver = new PricingProfileService(database.Context, new PricingAuditService(database.Context));

        Assert.Equal(current.Id, (await resolver.ResolveAsync(ServiceType.OnDemandDelivery, 7, null, Today, CancellationToken.None))?.Id);
        Assert.Equal(otherUnit.Id, (await resolver.ResolveAsync(ServiceType.OnDemandDelivery, 7, otherUnit.Id, Today, CancellationToken.None))?.Id);
        current.IsActive = false;
        await database.Context.SaveChangesAsync();
        Assert.Equal(general.Id, (await resolver.ResolveAsync(ServiceType.OnDemandDelivery, 7, null, Today, CancellationToken.None))?.Id);
    }

    [Fact]
    public async Task Resolve_UsesLatestEffectiveCustomerProfileWithoutChangingEarlierDates()
    {
        using var database = new EmailTestDatabase();
        database.Context.Clients.Add(EmailSamples.Order().Client);
        var old = Profile("January", BusinessUnit.Express, ServiceType.OnDemandDelivery, 7);
        old.EffectiveFrom = new DateOnly(2026, 1, 1);
        var next = Profile("July", BusinessUnit.Express, ServiceType.OnDemandDelivery, 7);
        next.EffectiveFrom = new DateOnly(2026, 7, 1);
        var future = Profile("Future", BusinessUnit.Express, ServiceType.OnDemandDelivery, 7);
        future.EffectiveFrom = new DateOnly(2027, 1, 1);
        database.Context.PricingProfiles.AddRange(old, next, future);
        await database.Context.SaveChangesAsync();
        var resolver = new PricingProfileService(database.Context, new PricingAuditService(database.Context));

        Assert.Equal(old.Id, (await resolver.ResolveAsync(ServiceType.OnDemandDelivery, 7, null, new DateOnly(2026, 6, 30), CancellationToken.None))?.Id);
        Assert.Equal(next.Id, (await resolver.ResolveAsync(ServiceType.OnDemandDelivery, 7, null, new DateOnly(2026, 7, 1), CancellationToken.None))?.Id);
        Assert.Equal(next.Id, (await resolver.ResolveAsync(ServiceType.OnDemandDelivery, 7, null, Today, CancellationToken.None))?.Id);
        Assert.Equal(future.Id, (await resolver.ResolveAsync(ServiceType.OnDemandDelivery, 7, null, new DateOnly(2027, 1, 1), CancellationToken.None))?.Id);
    }

    [Fact]
    public async Task Resolve_GeneralDefaultStillWinsOverMoreRecentNonDefault()
    {
        using var database = new EmailTestDatabase();
        var standard = Profile("Standard", BusinessUnit.Express, ServiceType.ContractedRoute);
        standard.IsDefault = true;
        var alternative = Profile("Alternative", BusinessUnit.Express, ServiceType.ContractedRoute);
        alternative.EffectiveFrom = Today;
        database.Context.PricingProfiles.AddRange(standard, alternative);
        await database.Context.SaveChangesAsync();
        var resolver = new PricingProfileService(database.Context, new PricingAuditService(database.Context));

        Assert.Equal(standard.Id, (await resolver.ResolveAsync(ServiceType.ContractedRoute, null, null, Today, CancellationToken.None))?.Id);
    }

    private static PricingProfile Profile(string name, BusinessUnit unit, ServiceType? service, int? clientId = null) =>
        new() { Name = name, BusinessUnit = unit, ServiceType = service, ClientId = clientId };
}
