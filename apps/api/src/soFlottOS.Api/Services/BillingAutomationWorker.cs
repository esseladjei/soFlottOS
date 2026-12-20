using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;

namespace soFlottOS.Api.Services;

public sealed class BillingAutomationOptions
{
    public bool Enabled { get; set; }
    public int PollingIntervalSeconds { get; set; } = 900;
    public int PaymentTermsDays { get; set; } = 14;

    public void Validate()
    {
        if (PollingIntervalSeconds is < 30 or > 86400 || PaymentTermsDays is < 1 or > 365)
            throw new InvalidOperationException(
                "BillingAutomation requires a polling interval of 30-86400 seconds and payment terms of 1-365 days.");
    }
}

public sealed class BillingAutomationWorker(
    IServiceScopeFactory scopeFactory,
    BillingAutomationOptions options,
    TimeProvider clock,
    ILogger<BillingAutomationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.PollingIntervalSeconds), clock);
        do
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (ConflictException ex)
            {
                logger.LogInformation(ex,
                    "Billing preparation conflicted with another operator or worker; it will be retried.");
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex,
                    "Billing preparation could not persist its work; inspect the database before the next retry.");
            }
            catch (DbException ex)
            {
                logger.LogError(ex, "Billing preparation could not reach the database; it will be retried.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var captured = await scope.ServiceProvider.GetRequiredService<BillingWorkService>().SyncDeliveriesAsync(ct);
        var through = DateOnly.FromDateTime(BusinessTime.ToLocal(clock.GetUtcNow()).DateTime);
        var drafts = await scope.ServiceProvider.GetRequiredService<BillingInvoiceService>()
            .PrepareDraftsAsync(new(through, options.PaymentTermsDays), ct);
        logger.LogInformation(
            "Billing preparation captured {DeliveryCount} completed deliveries and prepared {DraftCount} drafts. Approval, buyer reference, issuance and dispatch remain manual.",
            captured, drafts.Count);
    }
}