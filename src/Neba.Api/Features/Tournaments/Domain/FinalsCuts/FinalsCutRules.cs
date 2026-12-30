using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain.FinalsCuts;

/// <summary>How the size of the finals field is counted from entries ÷ the finals ratio.</summary>
internal enum FinalsFieldMethod
{
    /// <summary>Raised to the next bracket-friendly size, up to 64.</summary>
    Steps,

    /// <summary>Rounded down. The cap of 64 is applied when seeding.</summary>
    RoundedDown,
}

/// <summary>What a side cut bowler who missed the squad cut does to the at large spots.</summary>
internal enum FinalsSideCutMethod
{
    /// <summary>They take at large spots, so side cuts are filled first.</summary>
    TakeAtLargeSpots,

    /// <summary>They are added on top, after at large is filled.</summary>
    AddSpots,
}

/// <summary>The finals rules of one season and tournament type.</summary>
internal sealed record FinalsCutRules(FinalsFieldMethod Field, FinalsSideCutMethod SideCuts, int MinimumField)
{
    private const int FirstYear = 2026;
    private const int FirstRoundedDownYear = 2027;
    private const int MinimumChampionsField = 16;

    public static ErrorOr<FinalsCutRules> For(TournamentType type, DateOnly startDate)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (startDate.Year < FirstYear)
        {
            return TournamentErrors.FinalsReportsStartIn2026;
        }

        var champions = type == TournamentType.TournamentOfChampions;

        if (!champions && !type.ShowsSquadScores)
        {
            return TournamentErrors.NoFinalsCutRule;
        }

        if (champions && startDate.Year >= FirstRoundedDownYear)
        {
            return TournamentErrors.ChampionsFinalsRuleNotSet;
        }

        var minimumField = champions ? MinimumChampionsField : 0;

        return startDate.Year >= FirstRoundedDownYear
            ? new FinalsCutRules(FinalsFieldMethod.RoundedDown, FinalsSideCutMethod.AddSpots, 0)
            : new FinalsCutRules(
                FinalsFieldMethod.Steps,
                FinalsSideCutMethod.TakeAtLargeSpots,
                minimumField);
    }
}