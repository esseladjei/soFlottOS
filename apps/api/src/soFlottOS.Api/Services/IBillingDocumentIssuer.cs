using soFlottOS.Api.Domain.Entities;

namespace soFlottOS.Api.Services;

public interface IBillingDocumentIssuer
{
    Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken);
}
