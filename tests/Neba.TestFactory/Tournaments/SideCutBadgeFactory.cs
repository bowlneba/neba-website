using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.TestFactory.Tournaments;

public static class SideCutBadgeFactory
{
    public const string ValidAbbreviation = "SS";
    public const string ValidName = "Super Senior";
    public const string ValidColor = "#A7E3A1";

    public static SideCutBadge Create(string? abbreviation = null, string? name = null, string? color = null)
        => new(abbreviation ?? ValidAbbreviation, name ?? ValidName, color ?? ValidColor);
}
