using System.Text.Json;
using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Services;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class DigitalOpportunityTests
{
    [Fact]
    public async Task CreateAndUpdatePreserveDistinctBusinessPartners()
    {
        using var database = new EmailTestDatabase();
        var intermediary = Partner("Agency");
        var endClient = Partner("End client");
        database.Context.Clients.AddRange(intermediary, endClient);
        await database.Context.SaveChangesAsync();
        var service = new DigitalOpportunityService(database.Context);
        var request = Request() with { ClientId = intermediary.Id, IntermediaryId = intermediary.Id, EndClientId = endClient.Id };
        var opportunity = await service.Create(request, default);
        Assert.Equal(intermediary.Id, opportunity.IntermediaryId);
        Assert.Equal(endClient.Id, opportunity.EndClientId);

        var updated = await service.Update(opportunity.Id, request with { Status = DigitalOpportunityStatus.Won }, default);
        Assert.Equal(DigitalOpportunityStatus.Won, updated.Status);
        using var freshContext = database.NewContext();
        var persisted = await freshContext.DigitalOpportunities.FindAsync(opportunity.Id);
        Assert.Equal(endClient.Id, persisted!.EndClientId);
        Assert.Equal(intermediary.Id, persisted.IntermediaryId);
    }

    [Fact]
    public async Task InvalidPartnerAndDuplicateReferenceAreRejected()
    {
        using var database = new EmailTestDatabase();
        var service = new DigitalOpportunityService(database.Context);
        await service.Create(Request(), default);
        await Assert.ThrowsAsync<ConflictException>(() => service.Create(Request(), default));
        await Assert.ThrowsAsync<soFlottOS.Api.Common.ValidationException>(() =>
            service.Create(Request() with { Reference = "D-002", IntermediaryId = 999 }, default));
    }

    [Fact]
    public async Task OwnerCredentialsAreExcludedFromSerializedOpportunity()
    {
        using var database = new EmailTestDatabase();
        var owner = new User
        {
            Email = "admin@example.com",
            FullName = "Admin",
            PasswordHash = "password-hash",
            PasswordResetTokenHash = "reset-token-hash",
            Role = UserRole.Admin,
        };
        database.Context.Users.Add(owner);
        await database.Context.SaveChangesAsync();

        var opportunity = await new DigitalOpportunityService(database.Context)
            .Create(Request() with { OwnerId = owner.Id }, default);
        var json = JsonSerializer.Serialize(opportunity);

        Assert.Equal(owner.Id, opportunity.OwnerId);
        Assert.Same(owner, opportunity.Owner);
        Assert.DoesNotContain("password-hash", json);
        Assert.DoesNotContain("reset-token-hash", json);
        Assert.DoesNotContain("\"owner\"", json);
    }

    private static SaveDigitalOpportunityRequest Request() => new(
        "D-001", "Integration", "API", DigitalOpportunitySource.Agency, DigitalOpportunityStatus.New,
        null, null, null, null, null, null, null, null, null, null, null, null, null);

    private static Client Partner(string name) => new()
    {
        CompanyName = name, ContactPerson = "Contact", Email = $"{name.Replace(" ", "")}@example.com",
        Phone = "123", Street = "Street", City = "City", PostalCode = "12345", Country = "Germany"
    };
}
