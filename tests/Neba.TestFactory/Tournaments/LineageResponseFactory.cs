using Neba.Api.Contracts.Tournaments.Lineage;

namespace Neba.TestFactory.Tournaments;

public static class LineageResponseFactory
{
    public const string ValidArtifactId = "01JZ8K3M4N5P6Q7R8S9T0V1W4A";

    public static LineageSquadResponse Squad(
        string? squadId = null,
        DateTimeOffset? startsAt = null,
        int entries = 100,
        int? gamesPerSquad = 5,
        int gamesNotFinished = 2,
        int? games = 498,
        string source = "Bowled")
        => new()
        {
            SquadId = squadId ?? LineageGamesFactory.ValidSquadId,
            StartsAt = startsAt ?? new DateTimeOffset(2026, 10, 3, 10, 0, 0, TimeSpan.FromHours(-4)),
            Entries = entries,
            GamesPerSquad = gamesPerSquad,
            GamesNotFinished = gamesNotFinished,
            Games = games,
            Source = source
        };

    public static OfficialLineageResponse Official(
        int totalGames = 560,
        decimal rate = 3.50m,
        decimal? trophyDonation = 50m,
        bool includesProjection = false,
        string? artifactId = ValidArtifactId)
        => new()
        {
            Entries = 100,
            GamesPerSquad = 5,
            GamesNotFinished = 2,
            QualifyingGames = 498,
            FinalsGames = totalGames - 498,
            TotalGames = totalGames,
            Rate = rate,
            TrophyDonation = trophyDonation,
            Lineage = totalGames * rate,
            AmountOwed = Math.Max((totalGames * rate) - (trophyDonation ?? 0m), 0m),
            IncludesProjection = includesProjection,
            MadeAtUtc = LineageFiguresFactory.ValidMadeAtUtc,
            ArtifactId = artifactId
        };

    /// <summary>A final statement by default: one bowled squad, finals bowled, the rate set.</summary>
    public static LineageResponse Create(
        decimal? lineageRate = 3.50m,
        decimal? trophyDonation = 50m,
        int? typedFinalsGames = null,
        int entries = 100,
        int? teams = null,
        int? qualifyingGames = 498,
        int? finalsGames = 62,
        string finalsSource = "Bowled",
        int? finalistCount = null,
        bool canTypeFinalsGames = false,
        bool isFinal = true,
        IReadOnlyCollection<LineageSquadResponse>? squads = null,
        OfficialLineageResponse? official = null,
        bool officialDiffers = false)
    {
        var total = qualifyingGames + finalsGames;
        decimal? lineage = total is { } games && lineageRate is { } rate ? games * rate : null;

        return new()
        {
            LineageRate = lineageRate,
            TrophyDonation = trophyDonation,
            TypedFinalsGames = typedFinalsGames,
            Entries = entries,
            Teams = teams,
            GamesPerSquad = 5,
            GamesNotFinished = 2,
            QualifyingGames = qualifyingGames,
            FinalsGames = finalsGames,
            TotalGames = total,
            FinalsSource = finalsSource,
            FinalistCount = finalistCount,
            CanTypeFinalsGames = canTypeFinalsGames,
            IsFinal = isFinal,
            Lineage = lineage,
            AmountOwed = lineage is { } amount ? Math.Max(amount - (trophyDonation ?? 0m), 0m) : null,
            Squads = squads ?? [Squad()],
            Official = official,
            OfficialDiffers = officialDiffers
        };
    }
}
