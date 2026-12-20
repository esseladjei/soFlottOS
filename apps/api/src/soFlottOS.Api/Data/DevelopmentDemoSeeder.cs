using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Pricing;
using soFlottOS.Api.Services.Security;

namespace soFlottOS.Api.Data;

public sealed class DevelopmentDemoSeeder(
    AppDbContext db,
    IPasswordHasher passwords,
    BillingWorkService works,
    BillingInvoiceService invoices,
    IBusinessTransaction transaction,
    TimeProvider clock,
    ILogger<DevelopmentDemoSeeder> logger)
{
    public const string Prefix = "DEV-DEMO-";
    private static readonly JsonSerializerOptions Json = ExpressContractPricingService.JsonOptions;
    private const string Evidence = "Synthetic demo evidence only; not a real service or tax verification.";

    public static void ValidateTarget(string environment, string connectionString)
    {
        if (environment != Environments.Development)
            throw new InvalidOperationException("Demo seeding is permitted only in Development.");
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        if (target.Host is not ("localhost" or "127.0.0.1" or "::1") ||
            !(target.Database is "soflott_db" or "soflott_demo" ||
              target.Database?.StartsWith("billing_test_", StringComparison.Ordinal) == true))
            throw new InvalidOperationException(
                "Demo seeding requires a loopback PostgreSQL host and database soflott_db, soflott_demo or billing_test_*.");
    }

    public async Task SeedAsync(string password, CancellationToken ct = default)
    {
        PasswordPolicy.Validate(password);
        var reservedWork = await transaction.ExecuteAsync(async () =>
        {
            var admin = await AccountAsync("admin.demo@example.test", UserRole.Admin, password, ct);
            var driver = await AccountAsync("driver.demo@example.test", UserRole.Driver, password, ct);
            var customer = await AccountAsync("customer.demo@example.test", UserRole.Client, password, ct);
            var german = await ClientAsync("accounts.de@example.test", "DE Workshop", "DE", "DE123456789", customer, ct);
            var carrier = await ClientAsync("carrier@example.test", "DE Parcel Partner", "DE", "DE123456789", null, ct);
            var ireland = await ClientAsync("accounts.ie@example.test", "IE Software", "IE", "IE1234567A", null, ct);
            var british = await ClientAsync("accounts.uk@example.test", "UK Integration", "GB", null, null, ct);

            var (expressCosts, digitalCosts) = await CostsAsync(ct);
            var delivery = await ProfileAsync("Delivery", ServiceType.OnDemandDelivery, german, expressCosts,
                [(PricingUnit.Fixed, 12m, "Base fee"), (PricingUnit.Kilometre, 1.5m, "Distance")], ct);
            var route = await ProfileAsync("Route", ServiceType.ContractedRoute, german, expressCosts,
                [(PricingUnit.Fixed, 35m, "Route base"), (PricingUnit.Kilometre, 1.2m, "Distance"),
                    (PricingUnit.Stop, 2m, "Completed stops")], ct);
            var subcontract = await ProfileAsync("Parcels", ServiceType.Subcontracting, carrier, expressCosts,
                [(PricingUnit.Parcel, 5m, "Qualifying delivered parcels")], ct);
            var consulting = await ProfileAsync("Consulting", ServiceType.ItConsulting, ireland, digitalCosts,
                [(PricingUnit.Hour, 90m, "Approved engineering hours")], ct);
            var integration = await ProfileAsync("Integration", ServiceType.ApiIntegration, british, digitalCosts,
                [(PricingUnit.Project, 1200m, "Accepted API milestone")], ct);
            var maintenance = await ProfileAsync("Maintenance", ServiceType.MaintenanceSupport, german, digitalCosts,
                [(PricingUnit.Month, 180m, "Covered maintenance month")], ct);

            var routeContract = await ExpressAsync("ROUTE", german, route, admin, ct);
            var subContract = await ExpressAsync("SUBCONTRACT", carrier, subcontract, admin, ct);
            var consultingContract = await DigitalAsync("CONSULTING", ireland, consulting, admin, ct);
            var integrationContract = await DigitalAsync("API", british, integration, admin, ct);
            var maintenanceContract = await DigitalAsync("MAINTENANCE", german, maintenance, admin, ct);
            await OpportunityAsync(ireland, admin, consultingContract, ct);
            await OrdersAsync(german, driver, delivery, admin, ct);
            await SimulationAsync(route, admin, ct);

            var day = DateOnly.FromDateTime(BusinessTime.ToLocal(clock.GetUtcNow()).DateTime).AddDays(-2);
            var current = new CurrentUser(admin.Id, UserRole.Admin, admin.Email);
            await WorkAsync(new(german.Id, ServiceType.ContractedRoute, BillableWorkKind.Route,
                Prefix + "ROUTE-APPROVED", Prefix + "Completed route; 80 km, 6 stops", day, day,
                1, PricingUnit.Route, null, routeContract.Id, null, Evidence, null,
                TaxTreatment.StandardGermanVat, null, false, new(Kilometres: 80, Stops: 6)),
                BillableWorkStatus.Approved, current, ct);
            await WorkAsync(new(carrier.Id, ServiceType.Subcontracting, BillableWorkKind.Assignment,
                Prefix + "PARCELS-HELD", Prefix + "Partner statement differs; investigate", day, day,
                95, PricingUnit.Parcel, null, subContract.Id, null, Evidence, null,
                TaxTreatment.StandardGermanVat, null, false), BillableWorkStatus.Held, current, ct);
            await WorkAsync(new(ireland.Id, ServiceType.ItConsulting, BillableWorkKind.Timesheet,
                Prefix + "HOURS-PENDING", Prefix + "Consulting time awaiting approval", day, day,
                8, PricingUnit.Hour, null, null, consultingContract.Id, Evidence, null,
                TaxTreatment.ReverseChargeEu, Evidence, false), BillableWorkStatus.Pending, current, ct);
            await WorkAsync(new(british.Id, ServiceType.ApiIntegration, BillableWorkKind.Milestone,
                Prefix + "API-APPROVED", Prefix + "Shipment status API acceptance", day, day,
                1, PricingUnit.Project, null, null, integrationContract.Id, Evidence, null,
                TaxTreatment.NonTaxableThirdCountry, Evidence, false), BillableWorkStatus.Approved, current, ct);
            await WorkAsync(new(carrier.Id, ServiceType.Subcontracting, BillableWorkKind.Assignment,
                Prefix + "SELF-BILLING", Prefix + "Incoming voucher awaiting reconciliation", day, day,
                20, PricingUnit.Parcel, null, subContract.Id, null, Evidence, null,
                TaxTreatment.StandardGermanVat, null, true), BillableWorkStatus.Approved, current, ct);
            await WorkAsync(new(carrier.Id, ServiceType.Subcontracting, BillableWorkKind.Assignment,
                Prefix + "SELF-SETTLED", Prefix + "Reconciled incoming synthetic voucher", day, day,
                10, PricingUnit.Parcel, null, subContract.Id, null, Evidence, null,
                TaxTreatment.StandardGermanVat, null, true), BillableWorkStatus.Settled, current, ct);
            return await WorkAsync(new(german.Id, ServiceType.MaintenanceSupport, BillableWorkKind.Recurring,
                Prefix + "MAINTENANCE-DRAFT", Prefix + "Completed maintenance period", day.AddDays(-29), day,
                1, PricingUnit.Month, null, null, maintenanceContract.Id, Evidence, null,
                TaxTreatment.StandardGermanVat, null, false), BillableWorkStatus.Approved, current, ct);
        }, ct);

        // DraftAsync owns its reservation transaction. A rerun also recovers an interrupted seed.
        var draftWork = await db.BillableWorks.SingleAsync(x => x.Id == reservedWork, ct);
        if (draftWork.InvoiceId is null && draftWork.Status == BillableWorkStatus.Approved)
            await invoices.DraftAsync(new([reservedWork], 14, Prefix + "PO-MAINTENANCE"), ct);
        logger.LogInformation(
            "Local demo data is ready. Accounts: admin.demo@example.test, customer.demo@example.test, driver.demo@example.test. " +
            "Look for DEV-DEMO records. No invoices were issued, messages queued, or company settings changed.");
    }

    private async Task<User> AccountAsync(string email, UserRole role, string password, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, ct);
        if (user is not null)
        {
            if (user.Role != role || !passwords.Verify(password, user.PasswordHash))
                throw new ConflictException(
                    $"Demo account {email} already exists with a different role or password. Restore its original local credentials; seeding never resets accounts.");
            return user;
        }
        user = new User
        {
            Email = email, PasswordHash = passwords.Hash(password), FullName = Prefix + role,
            Role = role, PreferredLocale = "en",
            VehicleDescription = role == UserRole.Driver ? Prefix + "Van (synthetic)" : null,
            Availability = DriverAvailability.Offline
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }

    private async Task<Client> ClientAsync(string email, string name, string country, string? vat, User? user, CancellationToken ct)
    {
        var company = Prefix + name;
        var existing = await db.Clients.SingleOrDefaultAsync(x => x.Email == email && x.CompanyName == company, ct);
        if (existing is not null) return existing;
        var client = new Client
        {
            CompanyName = company, Email = email, ContactPerson = "Demo contact",
            Street = "Example Street 1", PostalCode = country == "IE" ? "D02 X285" : country == "GB" ? "SW1A 1AA" : "86150",
            City = country == "IE" ? "Dublin" : country == "GB" ? "London" : "Augsburg",
            Country = country, TaxIdNumber = vat, User = user,
            SpecialDeliveryInstructions = Evidence
        };
        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);
        return client;
    }

    private async Task<(CostProfile Express, CostProfile Digital)> CostsAsync(CancellationToken ct)
    {
        var profiles = db.CostProfiles.Include(x => x.Items).ThenInclude(x => x.CostItem)
            .Include(x => x.LabourProfile).Include(x => x.VehicleProfile);
        var express = await profiles.SingleOrDefaultAsync(x => x.Name == Prefix + "Express costs", ct);
        var digital = await profiles.SingleOrDefaultAsync(x => x.Name == Prefix + "Digital costs", ct);
        if (express is not null && digital is not null) return (express, digital);
        var category = await db.CostCategories.SingleOrDefaultAsync(x => x.Name == Prefix + "Operating assumptions", ct);
        if (category is null)
        {
            category = new CostCategory { Name = Prefix + "Operating assumptions", Description = Evidence };
            db.CostCategories.Add(category);
        }
        if (express is null)
        {
            express = new CostProfile
            {
                Name = Prefix + "Express costs", Description = Evidence, BusinessUnit = BusinessUnit.Express,
                Items = { new CostProfileItem { CostItem = new CostItem
                {
                    Name = Prefix + "Dispatch overhead", Category = category, BusinessUnit = BusinessUnit.Express,
                    Amount = 240m, Frequency = CostFrequency.Monthly, AllocationMethod = AllocationMethod.PerRoute,
                    AllocationDenominator = 240, CostType = CostType.Fixed
                } } }
            };
            db.CostProfiles.Add(express);
        }
        if (digital is null)
        {
            digital = new CostProfile
            {
                Name = Prefix + "Digital costs", Description = Evidence, BusinessUnit = BusinessUnit.Digital,
                LabourProfile = new LabourProfile
                {
                    Name = Prefix + "Developer", BusinessUnit = BusinessUnit.Digital,
                    AnnualGrossSalary = 48000, EmployerContributionPercent = 21,
                    PaidHoursPerWeek = 40, BillableUtilisationPercent = 75
                },
                Items = { new CostProfileItem { CostItem = new CostItem
                {
                    Name = Prefix + "Development tools", Category = category, BusinessUnit = BusinessUnit.Digital,
                    Amount = 100m, Frequency = CostFrequency.Monthly, AllocationMethod = AllocationMethod.PerHour,
                    AllocationDenominator = 1200, CostType = CostType.Fixed
                } } }
            };
            db.CostProfiles.Add(digital);
        }
        await db.SaveChangesAsync(ct);
        return (express, digital);
    }

    private async Task<PricingProfile> ProfileAsync(string name, ServiceType service, Client client,
        CostProfile costs, (PricingUnit Unit, decimal Rate, string Label)[] rates, CancellationToken ct)
    {
        var existing = await db.PricingProfiles.Include(x => x.Rates).SingleOrDefaultAsync(x => x.Name == Prefix + name, ct);
        if (existing is not null) return existing;
        var profile = new PricingProfile
        {
            Name = Prefix + name, Description = Evidence, Client = client, CostProfile = costs,
            BusinessUnit = costs.BusinessUnit, ServiceType = service, Strategy = PricingStrategyType.RateCard,
            Currency = "EUR", IsDefault = false
        };
        foreach (var (rate, index) in rates.Select((value, index) => (value, index)))
            profile.Rates.Add(new() { Unit = rate.Unit, Rate = rate.Rate, Label = rate.Label, SortOrder = index });
        db.PricingProfiles.Add(profile);
        await db.SaveChangesAsync(ct);
        db.PricingAuditEntries.Add(new()
        {
            EntityType = nameof(PricingProfile), EntityId = profile.Id, Action = PricingAuditAction.Created,
            Summary = Prefix + "Created synthetic customer-specific pricing; not actual expenses."
        });
        await db.SaveChangesAsync(ct);
        return profile;
    }

    private DateOnly Start => DateOnly.FromDateTime(BusinessTime.ToLocal(clock.GetUtcNow()).DateTime).AddYears(-1);

    private async Task<ExpressContract> ExpressAsync(string reference, Client client, PricingProfile profile, User admin, CancellationToken ct)
    {
        var existing = await db.ExpressContracts.SingleOrDefaultAsync(x => x.Reference == Prefix + reference, ct);
        if (existing is not null) return existing;
        var frozen = ContractPricingSnapshot.Capture(profile);
        var contract = new ExpressContract
        {
            Reference = Prefix + reference, Title = Prefix + reference, Client = client, ServiceType = profile.ServiceType!.Value,
            AgreementType = "Synthetic service agreement", StartDate = Start, Status = "Active", PaymentTerms = "14 days",
            BillingFrequency = "Monthly", PhysicalReference = Prefix + "FILE-" + reference,
            StorageLocation = "Demo folder only", Notes = Evidence,
            Rates = { new ExpressContractRate
            {
                EffectiveFrom = Start, ApprovedByUserId = admin.Id, ApprovedAt = clock.GetUtcNow(),
                PricingProfileId = profile.Id, PricingProfileVersion = profile.Version, PricingSource = "SoFlottProfile",
                ProfileSnapshotJson = JsonSerializer.Serialize(frozen.Profile, Json),
                CalculationSnapshotJson = JsonSerializer.Serialize(frozen, Json)
            } },
            Amendments = { new ExpressContractAmendment
            {
                Reference = Prefix + "NOTE", Description = Evidence, EffectiveDate = Start
            } }
        };
        db.ExpressContracts.Add(contract);
        await db.SaveChangesAsync(ct);
        return contract;
    }

    private async Task<DigitalContract> DigitalAsync(string reference, Client client, PricingProfile profile, User admin, CancellationToken ct)
    {
        var existing = await db.DigitalContracts.SingleOrDefaultAsync(x => x.Reference == Prefix + reference, ct);
        if (existing is not null) return existing;
        var contract = new DigitalContract
        {
            Reference = Prefix + reference, Title = Prefix + reference, Client = client, ServiceType = profile.ServiceType!.Value,
            ContractType = "ITServicesAgreement", StartDate = Start, Status = "Active", Currency = "EUR",
            BillingMethod = profile.ServiceType == ServiceType.ApiIntegration ? "FixedPrice" :
                profile.ServiceType == ServiceType.MaintenanceSupport ? "MonthlyRetainer" : "TimeAndMaterials",
            PaymentTerms = "14 days", ScopeSummary = Evidence,
            DocumentReference = Prefix + "FILE-" + reference,
            Rates = { new DigitalContractRate
            {
                EffectiveFrom = Start, ApprovedByUserId = admin.Id, ApprovedAt = clock.GetUtcNow(),
                PricingProfileId = profile.Id, PricingProfileVersion = profile.Version,
                SnapshotJson = JsonSerializer.Serialize(ContractPricingSnapshot.Capture(profile), Json)
            } }
        };
        db.DigitalContracts.Add(contract);
        await db.SaveChangesAsync(ct);
        return contract;
    }

    private async Task OpportunityAsync(Client client, User admin, DigitalContract contract, CancellationToken ct)
    {
        var reference = Prefix + "OPPORTUNITY";
        if (await db.DigitalOpportunities.AnyAsync(x => x.Reference == reference, ct)) return;
        var opportunity = new DigitalOpportunity
        {
            Reference = reference, Title = Prefix + "Customer portal discovery", Client = client,
            ServiceCategory = "ItConsulting", Source = DigitalOpportunitySource.Referral,
            Status = DigitalOpportunityStatus.Won, Owner = admin, EstimatedValue = 720,
            Description = Evidence, Probability = 100
        };
        db.DigitalOpportunities.Add(opportunity);
        await db.SaveChangesAsync(ct);
        if (contract.OpportunityId is null)
        {
            contract.OpportunityId = opportunity.Id;
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task OrdersAsync(Client client, User driver, PricingProfile profile, User admin, CancellationToken ct)
    {
        var added = false;
        foreach (var status in Enum.GetValues<OrderStatus>())
        {
            var reference = Prefix + "DELIVERY-" + status;
            if (await db.Orders.AnyAsync(x => x.ExternalReference == reference, ct)) continue;
            added = true;
            var now = clock.GetUtcNow().AddDays(-1);
            var assigned = status is OrderStatus.Assigned or OrderStatus.InTransit or OrderStatus.Delivered;
            var order = new Order
            {
                Client = client, AssignedDriver = assigned ? driver : null, ExternalReference = reference,
                PickupAddress = "Rathausplatz 1, 86150 Augsburg", PickupLat = 48.3683m, PickupLng = 10.8983m,
                DropoffAddress = "Bahnhofstrasse 1, 86150 Augsburg", DropoffLat = 48.3651m, DropoffLng = 10.8919m,
                PickupContactName = "Demo sender", DropoffContactName = "Demo recipient",
                SpecialInstructions = Evidence, DistanceKm = 20, EstimatedDurationMinutes = 30,
                WeightKg = 2, CargoCategory = CargoCategory.SmallBox, Status = status, VatRate = .19m,
                TaxTreatment = TaxTreatment.StandardGermanVat, NetPrice = 42, VatAmount = 7.98m, GrossPrice = 49.98m,
                AssignedAt = assigned ? now : null,
                PickedUpAt = status is OrderStatus.InTransit or OrderStatus.Delivered ? now.AddMinutes(10) : null,
                DeliveredAt = status == OrderStatus.Delivered ? now.AddMinutes(30) : null
            };
            if (status == OrderStatus.Delivered)
                order.ProofOfDelivery = new ProofOfDelivery
                {
                    RecipientName = "Demo recipient (synthetic)", DeliveredAt = now.AddMinutes(30),
                    GpsLatitude = 48.3651m, GpsLongitude = 10.8919m,
                    SignatureDataUrl = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Wl6vysAAAAASUVORK5CYII="
                };
            db.Orders.Add(order);
            await db.SaveChangesAsync(ct);
            var request = new PricingRequest(ServiceType.OnDemandDelivery, client.Id, new(Kilometres: 20, Deliveries: 1));
            var calculation = Calculation(profile, request, admin);
            order.NetPrice = calculation.FinalNetSellingPrice;
            order.VatAmount = calculation.VatAmount;
            order.GrossPrice = calculation.FinalGrossSellingPrice;
            calculation.OrderId = order.Id;
            db.PricingCalculations.Add(calculation);
            await db.SaveChangesAsync(ct);
            order.PricingCalculationId = calculation.Id;
            await db.SaveChangesAsync(ct);
        }
        if (!added || !await db.Orders.AnyAsync(x => x.AssignedDriverId == driver.Id &&
                                         (x.Status == OrderStatus.Assigned || x.Status == OrderStatus.InTransit), ct))
            return;
        driver.Availability = DriverAvailability.Busy;
        await db.SaveChangesAsync(ct);
    }

    private async Task SimulationAsync(PricingProfile profile, User admin, CancellationToken ct)
    {
        if (await db.PricingCalculations.AnyAsync(x => x.Name == Prefix + "Route simulation", ct)) return;
        var result = Calculation(profile,
            new(ServiceType.ContractedRoute, profile.ClientId, new(Kilometres: 80, Stops: 6, Routes: 1)), admin);
        result.Name = Prefix + "Route simulation";
        result.IsSimulation = true;
        db.PricingCalculations.Add(result);
        await db.SaveChangesAsync(ct);
    }

    private PricingCalculation Calculation(PricingProfile profile, PricingRequest request, User admin)
    {
        var result = PricingCalculator.Calculate(request, profile, TaxTreatment.StandardGermanVat, .19m, Start);
        return new PricingCalculation
        {
            BusinessUnit = profile.BusinessUnit, ServiceType = request.ServiceType, ClientId = request.ClientId,
            PricingProfileId = profile.Id, PricingProfileVersion = profile.Version, CostProfileId = profile.CostProfileId,
            Currency = "EUR", FinalNetSellingPrice = result.FinalNetSellingPrice,
            VatRate = result.VatRate, VatAmount = result.VatAmount, FinalGrossSellingPrice = result.FinalGrossSellingPrice,
            TaxTreatment = result.TaxTreatment, TotalEstimatedCost = result.TotalEstimatedCost,
            DirectCosts = result.DirectCosts, AllocatedOverhead = result.AllocatedOverhead,
            LabourCosts = result.LabourCosts, VehicleCosts = result.VehicleCosts, RiskAllowance = result.RiskAllowance,
            ExpectedProfit = result.ExpectedProfit, ExpectedMarginPercent = result.ExpectedMarginPercent,
            Status = result.Status, InputJson = JsonSerializer.Serialize(request, Json),
            BreakdownJson = JsonSerializer.Serialize(result, Json), CreatedByUserId = admin.Id
        };
    }

    private async Task<int> WorkAsync(CreateBillableWorkRequest request, BillableWorkStatus status, CurrentUser admin, CancellationToken ct)
    {
        var existing = await db.BillableWorks.SingleOrDefaultAsync(x => x.Reference == request.Reference && x.Kind == request.Kind, ct);
        if (existing is not null) return existing.Id;
        var work = await works.CreateAsync(request, ct);
        if (status == BillableWorkStatus.Held)
            await works.HoldAsync(work.Id, Evidence + " Partner quantity differs by five parcels.", ct);
        else if (status is BillableWorkStatus.Approved or BillableWorkStatus.Settled)
        {
            await works.ApproveAsync(work.Id, Evidence, admin, ct);
            if (status == BillableWorkStatus.Settled)
                await works.SettleAsync(work.Id,
                    new(Prefix + "VOUCHER", work.NetTotal * 1.19m, clock.GetUtcNow().AddDays(-1), Evidence), ct);
        }
        return work.Id;
    }
}
