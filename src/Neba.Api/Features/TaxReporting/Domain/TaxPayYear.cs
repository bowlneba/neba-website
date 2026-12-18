using ErrorOr;

using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A tax year whose pay is marked complete. No row means the year is in progress.</summary>
internal sealed class TaxPayYear
{
    private TaxPayYear()
    {
    }

    public int TaxYear { get; private init; }

    public string CompletedBy { get; private init; } = null!;

    [PrivateData]
    public string CompletedByName { get; private init; } = null!;

    public DateTimeOffset CompletedAtUtc { get; private init; }

    /// <summary>The handler passes the facts. A warning needs acknowledging; it never blocks.</summary>
    public static ErrorOr<TaxPayYear> MarkComplete(
        int taxYear, FilingActor actor, DateTimeOffset now, bool hasWarnings, bool acknowledged)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (taxYear is < Domain.TaxYear.MinYear or > Domain.TaxYear.MaxYear)
        {
            return TaxPayErrors.YearInvalid;
        }

        if (hasWarnings && !acknowledged)
        {
            return TaxPayErrors.YearWarningsNotAcknowledged;
        }

        return new TaxPayYear
        {
            TaxYear = taxYear,
            CompletedBy = actor.Id,
            CompletedByName = actor.Name,
            CompletedAtUtc = now,
        };
    }
}
