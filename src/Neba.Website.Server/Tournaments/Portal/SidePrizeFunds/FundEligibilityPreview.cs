namespace Neba.Website.Server.Tournaments.Portal.SidePrizeFunds;

internal sealed record FundPreviewRow(string Who, bool CanWin);

/// <summary>Who a fund's rules let win, by age band and gender.</summary>
internal static class FundEligibilityPreview
{
    public static IReadOnlyList<FundPreviewRow> For(int? minimum, int? maximum, string gender)
    {
        // Every age at which someone starts or stops fitting.
        int[] limits = [.. new[] { minimum, maximum + 1 }.OfType<int>().Where(a => a > 0).Distinct().Order()];
        int?[] from = [null, .. limits];
        int?[] to = [.. limits.Select(limit => (int?)(limit - 1)), null];
        (string Label, string Value)[] genders = gender.Length == 0
            ? [("Anyone", "")]
            : [("Women", "F"), ("Men", "M")];

        return
        [
            .. genders.SelectMany(g => from.Select((low, band) =>
            {
                var high = to[band];

                // An open band does not fit a bound on that side, and a null compares false.
                var fits = g.Value == gender
                    && (minimum is null || low >= minimum)
                    && (maximum is null || high <= maximum);

                return new FundPreviewRow($"{g.Label}, {SidePrizeFundText.Ages(low, high) ?? "any age"}", fits);
            }))
        ];
    }
}
