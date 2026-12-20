using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Dtos.Pricing;

namespace soFlottOS.Api.Services.Pricing;

// Unlike a profile reference, this contains every input needed by the calculator.
internal sealed record ContractPricingSnapshot(PricingProfileResponse Profile, ContractCostSnapshot? Costs)
{
    public static ContractPricingSnapshot Capture(PricingProfile profile) =>
        new(PricingProfileService.ToResponse(profile), profile.CostProfile is { } cost ? ContractCostSnapshot.Capture(cost) : null);

    public PricingProfile ToProfile()
    {
        var p = Profile;
        var profile = new PricingProfile
        {
            Id = p.Id, Name = p.Name, Description = p.Description, BusinessUnit = p.BusinessUnit, ServiceType = p.ServiceType,
            ClientId = p.ClientId, CostProfileId = p.CostProfileId, CostProfile = Costs?.ToProfile(),
            Strategy = p.Strategy, MarkupPercent = p.MarkupPercent, TargetMarginPercent = p.TargetMarginPercent,
            FixedPrice = p.FixedPrice, MinimumPrice = p.MinimumPrice, MinimumMarginPercent = p.MinimumMarginPercent,
            Currency = p.Currency, Version = p.Version, IsActive = p.IsActive, EffectiveFrom = p.EffectiveFrom, EffectiveTo = p.EffectiveTo
        };
        foreach (var rate in p.Rates)
            profile.Rates.Add(new PricingProfileRate { Id = rate.Id, Label = rate.Label, Unit = rate.Unit,
                Rate = rate.Rate, IncludedQuantity = rate.IncludedQuantity, SortOrder = rate.SortOrder });
        return profile;
    }
}

internal sealed record ContractCostSnapshot(int Id, string Name, int Version, RiskAllowanceMethod RiskAllowanceMethod,
    decimal RiskAllowanceValue, VehicleProfile? Vehicle, LabourProfile? Labour, IReadOnlyList<ContractCostItemSnapshot> Items)
{
    public static ContractCostSnapshot Capture(CostProfile cost) => new(cost.Id, cost.Name, cost.Version,
        cost.RiskAllowanceMethod, cost.RiskAllowanceValue, cost.VehicleProfile, cost.LabourProfile,
        cost.Items.Select(link => ContractCostItemSnapshot.Capture(link.CostItem)).ToList());

    public CostProfile ToProfile()
    {
        var cost = new CostProfile { Id = Id, Name = Name, Version = Version, RiskAllowanceMethod = RiskAllowanceMethod,
            RiskAllowanceValue = RiskAllowanceValue, VehicleProfile = Vehicle, LabourProfile = Labour };
        foreach (var item in Items)
            cost.Items.Add(new CostProfileItem { CostItem = item.ToItem() });
        return cost;
    }
}

internal sealed record ContractCostItemSnapshot(int Id, string Name, CostType CostType, decimal Amount,
    CostFrequency Frequency, AllocationMethod AllocationMethod, decimal? AllocationDenominator,
    DateOnly? EffectiveFrom, DateOnly? EffectiveTo, bool IsActive)
{
    public static ContractCostItemSnapshot Capture(CostItem item) => new(item.Id, item.Name, item.CostType, item.Amount,
        item.Frequency, item.AllocationMethod, item.AllocationDenominator, item.EffectiveFrom, item.EffectiveTo, item.IsActive);

    public CostItem ToItem() => new() { Id = Id, Name = Name, CostType = CostType, Amount = Amount, Frequency = Frequency,
        AllocationMethod = AllocationMethod, AllocationDenominator = AllocationDenominator,
        EffectiveFrom = EffectiveFrom, EffectiveTo = EffectiveTo, IsActive = IsActive };
}
