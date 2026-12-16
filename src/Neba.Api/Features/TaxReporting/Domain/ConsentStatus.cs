using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Whether the bowler has agreed to get their copy online.</summary>
internal sealed class ConsentStatus
    : SmartEnum<ConsentStatus>
{
    public static readonly ConsentStatus NotYetConsented = new(ConsentStatusValues.NotYetConsented, 1);
    public static readonly ConsentStatus Consented = new(ConsentStatusValues.Consented, 2);

    private ConsentStatus(string name, int value)
        : base(name, value)
    {
    }
}
