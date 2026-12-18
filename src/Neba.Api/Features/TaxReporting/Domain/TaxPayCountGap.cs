using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a tournament keeps a year's pay entry count from being final.</summary>
internal sealed class TaxPayCountGap
    : SmartEnum<TaxPayCountGap>
{
    public static readonly TaxPayCountGap Unfinished = new(TaxPayCountGapValues.Unfinished, 0);

    public static readonly TaxPayCountGap NoResults = new(TaxPayCountGapValues.NoResults, 1);

    // TEMPORARY: remove when registrations move to the website.
    public static readonly TaxPayCountGap CountMissing = new(TaxPayCountGapValues.CountMissing, 2);

    private TaxPayCountGap(string name, int value)
        : base(name, value)
    { }
}
