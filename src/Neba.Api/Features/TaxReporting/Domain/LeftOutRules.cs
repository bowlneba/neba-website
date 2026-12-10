using Neba.Api.Contacts.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

internal static class LeftOutRules
{
    /// <summary>Every reason that applies. No address is not left out. The reader's SQL filter copies this.</summary>
    public static IReadOnlyCollection<LeftOutReason> ReasonsFor(bool isDeceased, Country? country)
    {
        List<LeftOutReason> reasons = [];

        if (isDeceased)
        {
            reasons.Add(LeftOutReason.Deceased);
        }

        if (country is not null && country != Country.UnitedStates)
        {
            reasons.Add(LeftOutReason.OutsideUnitedStates);
        }

        return reasons;
    }

    public static bool IsLeftOut(bool isDeceased, Country? country)
        => ReasonsFor(isDeceased, country).Count > 0;
}
