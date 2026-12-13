using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Checks a name and SSN with the IRS through a vendor. The only place that knows the vendor's shapes is behind it.
/// </summary>
internal interface ITinMatcher
{
    Task<TinSubmitResult> SubmitAsync(Guid requestId, Name name, Encrypted<BowlerPii> ssn, CancellationToken ct);

    Task<TinStatusResult> GetStatusAsync(string submissionId, string recordId, CancellationToken ct);

    /// <summary>Looks for a request whose reply never arrived.</summary>
    Task<TinLookupResult> FindAsync(Guid requestId, DateOnly from, DateOnly to, CancellationToken ct);
}
