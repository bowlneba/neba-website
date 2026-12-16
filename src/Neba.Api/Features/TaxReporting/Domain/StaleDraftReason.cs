using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a draft is out of date.</summary>
internal sealed class StaleDraftReason
    : SmartEnum<StaleDraftReason>
{
    public static readonly StaleDraftReason Amount = new(StaleDraftReasonValues.Amount, 1);
    public static readonly StaleDraftReason BowlerName = new(StaleDraftReasonValues.Name, 2);
    public static readonly StaleDraftReason Email = new(StaleDraftReasonValues.Email, 3);
    public static readonly StaleDraftReason Address = new(StaleDraftReasonValues.Address, 4);
    public static readonly StaleDraftReason Ssn = new(StaleDraftReasonValues.Ssn, 5);
    public static readonly StaleDraftReason NoLongerEligible = new(StaleDraftReasonValues.NoLongerEligible, 6);

    private StaleDraftReason(string name, int value)
        : base(name, value)
    {
    }
}
