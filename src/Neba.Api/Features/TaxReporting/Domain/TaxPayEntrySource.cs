using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Where a tournament's pay entry count comes from.</summary>
internal sealed class TaxPayEntrySource
    : SmartEnum<TaxPayEntrySource>
{
    public static readonly TaxPayEntrySource Registrations = new(TaxPayEntrySourceValues.Registrations, 0);

    private TaxPayEntrySource(string name, int value)
        : base(name, value)
    { }
}