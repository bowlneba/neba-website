using Neba.Website.Server.Tournaments.Detail;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundSourceViewModelFactory
{
    public const string ValidName = "Sample Pro Shop";
    public const decimal ValidAmount = 1000m;

    public static SidePrizeFundSourceViewModel Create(
        string? name = null, string? sponsorSlug = null, Uri? logoUrl = null, decimal? amount = null)
        => new(name ?? ValidName, sponsorSlug, logoUrl, amount ?? ValidAmount);
}