using System.Text.Json;
using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Services;

internal sealed record BillingSellingLine(string Description, decimal Quantity, PricingUnit Unit, decimal UnitPrice, decimal NetTotal);

internal static class BillingSellingPrices
{
    private static readonly JsonSerializerOptions Json = ExpressContractPricingService.JsonOptions;

    internal static PricingQuantities Quantities(PricingUnit unit, decimal quantity) => unit switch
    {
        PricingUnit.Kilometre => new(Kilometres: quantity), PricingUnit.Hour => new(Hours: quantity),
        PricingUnit.Day => new(Days: quantity), PricingUnit.Delivery => new(Deliveries: quantity),
        PricingUnit.Stop => new(Stops: quantity), PricingUnit.Parcel => new(Parcels: quantity),
        PricingUnit.Route => new(Routes: quantity), PricingUnit.Project => new(Projects: quantity),
        PricingUnit.Month => new(Months: quantity), PricingUnit.Fixed when quantity == 1 => new(),
        _ => throw new ValidationException("Fixed work requires quantity one.")
    };

    internal static void ValidateQuantities(PricingQuantities quantities)
    {
        decimal?[] values = [quantities.Kilometres, quantities.Hours, quantities.Days, quantities.Deliveries,
            quantities.Stops, quantities.Parcels, quantities.Routes, quantities.Projects, quantities.Months];
        if (values.Any(x => x is < 0 or > 1000000 || x.HasValue && decimal.Round(x.Value, 4) != x.Value))
            throw new ValidationException("Actual quantities must be between zero and one million, with at most four decimals.");
    }

    internal static PricingQuantities WithPrimary(PricingQuantities actual, PricingUnit unit, decimal quantity)
    {
        var existing = unit switch
        {
            PricingUnit.Kilometre => actual.Kilometres, PricingUnit.Hour => actual.Hours,
            PricingUnit.Day => actual.Days, PricingUnit.Delivery => actual.Deliveries,
            PricingUnit.Stop => actual.Stops, PricingUnit.Parcel => actual.Parcels,
            PricingUnit.Route => actual.Routes, PricingUnit.Project => actual.Projects,
            PricingUnit.Month => actual.Months, _ => null
        };
        if (existing.HasValue && existing != quantity)
            throw new ValidationException("The primary quantity must match its actual quantity.");
        return unit switch
        {
            PricingUnit.Kilometre => actual with { Kilometres = quantity }, PricingUnit.Hour => actual with { Hours = quantity },
            PricingUnit.Day => actual with { Days = quantity }, PricingUnit.Delivery => actual with { Deliveries = quantity },
            PricingUnit.Stop => actual with { Stops = quantity }, PricingUnit.Parcel => actual with { Parcels = quantity },
            PricingUnit.Route => actual with { Routes = quantity }, PricingUnit.Project => actual with { Projects = quantity },
            PricingUnit.Month => actual with { Months = quantity }, PricingUnit.Fixed when quantity == 1 => actual,
            _ => throw new ValidationException("Fixed work requires quantity one.")
        };
    }

    internal static IReadOnlyList<BillingSellingLine> FromCalculation(PricingResult result, PricingProfile? profile, PricingQuantities quantities)
    {
        if (result.Status == CalculationStatus.Error)
            throw new ValidationException("The agreed pricing cannot be calculated: " + string.Join(" ", result.Errors));
        var rates = profile?.Strategy == PricingStrategyType.RateCard
            ? profile.Rates.OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToArray() : [];
        var lines = new List<BillingSellingLine>();
        for (var index = 0; index < result.PriceLines.Count; index++)
        {
            var price = result.PriceLines[index];
            if (price.Amount == 0) continue;
            decimal quantity = price.Amount < 0 ? -1 : 1, unitPrice = Math.Abs(price.Amount);
            var unit = PricingUnit.Fixed;
            if (index < rates.Length)
            {
                var rate = rates[index];
                quantity = rate.Unit == PricingUnit.Fixed ? 1 : Math.Max(0, quantities.For(rate.Unit) - rate.IncludedQuantity);
                unit = rate.Unit;
                unitPrice = rate.Rate;
            }
            else if (profile is null && price.Unit is { } storedUnit && price.Rate is > 0)
            {
                var bookedQuantity = quantities.For(storedUnit);
                if (bookedQuantity > 0 && decimal.Round(bookedQuantity, 4) == bookedQuantity &&
                    bookedQuantity * price.Rate.Value == price.Amount)
                {
                    quantity = bookedQuantity;
                    unit = storedUnit;
                    unitPrice = price.Rate.Value;
                }
            }
            if (quantity == 0 || unitPrice < 0 || decimal.Round(unitPrice, 4) != unitPrice || PricingCalculator.Round(quantity * unitPrice) != price.Amount)
                throw new ConflictException("The frozen selling calculation cannot be represented as invoice lines.");
            var description = profile?.Strategy is PricingStrategyType.CostPlus or PricingStrategyType.TargetMargin
                && index == 0 ? "Agreed service price" : price.Label;
            lines.Add(new(description, quantity, unit, unitPrice, price.Amount));
        }
        if (lines.Count == 0 && result.FinalNetSellingPrice == 0)
            lines.Add(new("Agreed price", 1, PricingUnit.Fixed, 0, 0));
        if (lines.Count == 0 || lines.Sum(x => x.NetTotal) != result.FinalNetSellingPrice)
            throw new ConflictException("The frozen selling lines do not reconcile with the calculated price.");
        return lines;
    }

    internal static string Snapshot(string source, IReadOnlyList<BillingSellingLine> lines, PricingQuantities? quantities = null,
        int? contractRateId = null, int? orderId = null) =>
        JsonSerializer.Serialize(new { source, contractRateId, orderId, actualQuantities = quantities, priceLines = lines }, Json);

    internal static IReadOnlyList<BillingSellingLine> Read(BillableWork work)
    {
        using var document = JsonDocument.Parse(work.PricingSnapshot);
        if (!document.RootElement.TryGetProperty("priceLines", out var value))
            return [new(work.Description, work.Quantity, work.Unit, work.UnitPrice,
                PricingCalculator.Round(work.Quantity * work.UnitPrice))];
        var lines = value.Deserialize<List<BillingSellingLine>>(Json)
                    ?? throw new ConflictException("Stored selling lines are unavailable.");
        if (lines.Count == 0 || lines.Any(x => string.IsNullOrWhiteSpace(x.Description) || x.Quantity == 0 ||
            x.UnitPrice < 0 || !Enum.IsDefined(x.Unit) || decimal.Round(x.UnitPrice, 4) != x.UnitPrice ||
            PricingCalculator.Round(x.Quantity * x.UnitPrice) != x.NetTotal))
            throw new ConflictException("Stored selling lines are invalid.");
        return lines;
    }
}
