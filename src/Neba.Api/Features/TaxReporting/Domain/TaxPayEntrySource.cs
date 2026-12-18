using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Where a tournament's pay entry count comes from.</summary>
internal sealed class TaxPayEntrySource
    : SmartEnum<TaxPayEntrySource>
{
    public static readonly TaxPayEntrySource SquadScores = new(TaxPayEntrySourceValues.SquadScores, 0);

    // TEMPORARY: remove when registrations move to the website.
    public static readonly TaxPayEntrySource SoftwareCheckIns = new(TaxPayEntrySourceValues.SoftwareCheckIns, 1);

    private TaxPayEntrySource(string name, int value)
        : base(name, value)
    { }
}
