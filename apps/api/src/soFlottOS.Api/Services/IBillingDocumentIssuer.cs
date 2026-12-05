using soFlottOS.Api.Domain.Entities;

namespace soFlottOS.Api.Services;

public interface IBillingDocumentIssuer
{
    Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken);
}

public sealed class UnavailableBillingDocumentIssuer : IBillingDocumentIssuer
{
    public Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Validated billing document generation is not configured; issuance is blocked.");
}
