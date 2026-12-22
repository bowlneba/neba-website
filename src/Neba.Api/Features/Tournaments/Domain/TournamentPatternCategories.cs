namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// The length and ratio categories a tournament shows: the oil pattern's when it has exactly one, otherwise
/// the saved ones. A tournament with two patterns has no single answer, so it shows the saved ones.
/// </summary>
internal static class TournamentPatternCategories
{
    public static (string? Length, string? Ratio) Resolve(
        string? savedLength,
        string? savedRatio,
        IReadOnlyCollection<(int Length, decimal LeftRatio, decimal RightRatio)> patterns)
    {
        if (patterns.Count != 1)
        {
            return (savedLength, savedRatio);
        }

        var (length, leftRatio, rightRatio) = patterns.Single();

        return (
            PatternLengthCategory.FromLength(length).Name,
            PatternRatioCategory.FromRatio(Math.Max(leftRatio, rightRatio)).Name);
    }
}
