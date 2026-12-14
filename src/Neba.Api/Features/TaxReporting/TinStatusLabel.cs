using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The status shown for a bowler. "No SSN" is not stored: no SSN is on file and the website does not own it.
/// </summary>
internal static class TinStatusLabel
{
    public static string For(BowlerTaxProfile? profile, bool hasSsn)
        => !hasSsn && (profile is null || profile.Owner != NameOwner.Website)
            ? TinStatusValues.NoSsn
            : (profile?.Status ?? TinStatus.Unverified).Name;
}