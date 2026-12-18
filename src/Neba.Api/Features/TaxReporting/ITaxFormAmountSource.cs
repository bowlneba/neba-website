using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>The amounts behind one kind of tax form.</summary>
internal interface ITaxFormAmountSource
{
    /// <summary>The form these amounts are reported on.</summary>
    TaxForm Form { get; }

    /// <summary>Bowlers at or over the year's threshold for this form, not left out.</summary>
    Task<IReadOnlyList<TaxFormAmount>> ListReportableAsync(int year, CancellationToken ct);

    /// <summary>Reportable and left-out bowlers at or over the threshold, in one read.</summary>
    Task<AtOrOverAmounts> ListAtOrOverAsync(int year, CancellationToken ct);

    /// <summary>These bowlers' earnings, whatever the threshold or left-out rules. A bowler with none is absent.</summary>
    Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
        int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct);
}