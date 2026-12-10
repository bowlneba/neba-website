using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a bowler with earnings is left out of 1099 filing.</summary>
internal sealed class LeftOutReason
    : SmartEnum<LeftOutReason>
{
    public static readonly LeftOutReason Deceased = new(LeftOutReasonValues.Deceased, 0);

    public static readonly LeftOutReason OutsideUnitedStates = new(LeftOutReasonValues.OutsideUnitedStates, 1);

    private LeftOutReason(string name, int value)
        : base(name, value)
    { }
}
