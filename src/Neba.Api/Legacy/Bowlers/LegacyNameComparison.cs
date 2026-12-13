using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Compares a name the website owns with the Software's row, which no longer changes it.
/// </summary>
internal static class LegacyNameComparison
{
    private static readonly OwnedField[] NameFields =
        [OwnedField.FirstName, OwnedField.MiddleName, OwnedField.LastName, OwnedField.Suffix];

    extension(BowlerTaxProfile profile)
    {
        /// <summary>For a website-owned name, records and clears differences. True when the list changed.</summary>
        public bool CompareNameWithSoftware(Name website, LegacyBowlerRow row, DateTimeOffset now)
        {
            if (profile.Owner != NameOwner.Website)
            {
                return false;
            }

            var (firstName, _) = row.FirstName.ExtractQuotedNickname();
            var suffix = LegacyBowlerMapping.MapSuffix(row.Suffix)?.Value ?? row.Suffix;
            var differing = TinNameComparer.Compare(website, firstName, row.MiddleInitial, row.LastName, suffix);
            var changed = false;

            foreach (var field in NameFields)
            {
                changed |= differing.Contains(field)
                    ? profile.RecordDifference(field, now)
                    : profile.ClearDifference(field);
            }

            return changed;
        }
    }
}
