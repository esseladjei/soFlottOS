using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;

namespace soFlottOS.Api.Services;

public sealed record SaveDigitalOpportunityRequest(
    [property: Required, StringLength(100)] string Reference,
    [property: Required, StringLength(250)] string Title,
    [property: Required, StringLength(150)] string ServiceCategory,
    DigitalOpportunitySource Source,
    DigitalOpportunityStatus Status,
    int? ClientId,
    int? IntermediaryId,
    int? EndClientId,
    [property: StringLength(4000)] string? Description,
    [property: StringLength(4000)] string? Requirements,
    [property: StringLength(2000)] string? RequiredSkills,
    [property: Range(0, 999999999999999d)] decimal? EstimatedValue,
    [property: Range(0, 999999999999999d)] decimal? ProposedRate,
    [property: StringLength(150)] string? ExpectedDuration,
    DateOnly? ExpectedStartDate,
    [property: Range(0, 100)] int? Probability,
    int? OwnerId,
    [property: StringLength(4000)] string? Notes);

public sealed class DigitalOpportunityService(AppDbContext db)
{
    public async Task<IReadOnlyList<DigitalOpportunity>> List(CancellationToken ct) =>
        await db.DigitalOpportunities.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync(ct);

    public async Task<DigitalOpportunity> Get(int id, CancellationToken ct) =>
        await db.DigitalOpportunities.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct)
        ?? throw new NotFoundException("Opportunity not found.");

    public async Task<DigitalOpportunity> Create(SaveDigitalOpportunityRequest request, CancellationToken ct)
    {
        await ValidateRequest(request, null, ct);
        var opportunity = new DigitalOpportunity();
        Apply(opportunity, request);
        db.DigitalOpportunities.Add(opportunity);
        await db.SaveChangesAsync(ct);
        return opportunity;
    }

    public async Task<DigitalOpportunity> Update(int id, SaveDigitalOpportunityRequest request, CancellationToken ct)
    {
        var opportunity = await db.DigitalOpportunities.FindAsync([id], ct)
            ?? throw new NotFoundException("Opportunity not found.");
        await ValidateRequest(request, id, ct);
        Apply(opportunity, request);
        await db.SaveChangesAsync(ct);
        return opportunity;
    }

    private async Task ValidateRequest(SaveDigitalOpportunityRequest request, int? id, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Source)) throw new Common.ValidationException("Invalid opportunity source.");
        if (!Enum.IsDefined(request.Status)) throw new Common.ValidationException("Invalid opportunity status.");
        if (string.IsNullOrWhiteSpace(request.Reference) || string.IsNullOrWhiteSpace(request.Title) ||
            string.IsNullOrWhiteSpace(request.ServiceCategory))
            throw new Common.ValidationException("Reference, title and service category are required.");
        if (await db.DigitalOpportunities.AnyAsync(x => x.Reference == request.Reference.Trim() && x.Id != id, ct))
            throw new ConflictException("Reference already exists.");
        foreach (var partnerId in new[] { request.ClientId, request.IntermediaryId, request.EndClientId }.Where(x => x.HasValue).Distinct())
            if (!await db.Clients.AnyAsync(x => x.Id == partnerId, ct))
                throw new Common.ValidationException($"Business partner {partnerId} does not exist.");
        if (request.OwnerId is { } ownerId && !await db.Users.AnyAsync(x => x.Id == ownerId && x.Role == UserRole.Admin, ct))
            throw new Common.ValidationException("Owner must be an administrator.");
    }

    private static void Apply(DigitalOpportunity opportunity, SaveDigitalOpportunityRequest request)
    {
        opportunity.Reference = request.Reference.Trim();
        opportunity.Title = request.Title.Trim();
        opportunity.ServiceCategory = request.ServiceCategory.Trim();
        opportunity.Source = request.Source;
        opportunity.Status = request.Status;
        opportunity.ClientId = request.ClientId;
        opportunity.IntermediaryId = request.IntermediaryId;
        opportunity.EndClientId = request.EndClientId;
        opportunity.Description = request.Description;
        opportunity.Requirements = request.Requirements;
        opportunity.RequiredSkills = request.RequiredSkills;
        opportunity.EstimatedValue = request.EstimatedValue;
        opportunity.ProposedRate = request.ProposedRate;
        opportunity.ExpectedDuration = request.ExpectedDuration;
        opportunity.ExpectedStartDate = request.ExpectedStartDate;
        opportunity.Probability = request.Probability;
        opportunity.OwnerId = request.OwnerId;
        opportunity.Notes = request.Notes;
    }
}
