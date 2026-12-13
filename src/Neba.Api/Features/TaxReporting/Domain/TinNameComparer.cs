using System.Text;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// Compares the legal name the website owns with the software's.
/// </summary>
internal static class TinNameComparer
{
    /// <summary>The owned fields whose software value differs. Takes raw text, so a blank name cannot fail a row.</summary>
    public static IReadOnlyCollection<OwnedField> Compare(
        Name owned, string? firstName, string? middle, string? lastName, string? suffix)
    {
        ArgumentNullException.ThrowIfNull(owned);

        List<OwnedField> differs = [];

        if (Normalize(owned.FirstName) != Normalize(firstName))
        {
            differs.Add(OwnedField.FirstName);
        }

        if (MiddleDiffers(Normalize(owned.MiddleName), Normalize(middle)))
        {
            differs.Add(OwnedField.MiddleName);
        }

        if (Normalize(owned.LastName) != Normalize(lastName))
        {
            differs.Add(OwnedField.LastName);
        }

        var theirSuffix = Normalize(suffix).TrimEnd('.');

        if (theirSuffix.Length > 0 && Normalize(owned.Suffix?.Value).TrimEnd('.') != theirSuffix)
        {
            differs.Add(OwnedField.Suffix);
        }

        return differs;
    }

    // A blank middle name in the software never counts, and a full name matches its initial.
    private static bool MiddleDiffers(string ours, string theirs)
    {
        ours = ours.TrimEnd('.');
        theirs = theirs.TrimEnd('.');

        if (theirs.Length == 0 || ours == theirs)
        {
            return false;
        }

        var initialMatch = ours.Length > 0 && (ours.Length == 1 || theirs.Length == 1) && ours[0] == theirs[0];

        return !initialMatch;
    }

    private static string Normalize(string? value)
        => (value ?? string.Empty).Trim().Normalize(NormalizationForm.FormC).ToUpperInvariant();
}
