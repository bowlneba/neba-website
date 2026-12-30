using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Tournaments;

public static class FinalsCutReadingFactory
{
    public static readonly DateOnly ValidStartDate = new(2027, 7, 10);

    public const string ValidPoolColor = "#1F5FBF";

    private static readonly DateTimeOffset ValidSquadStart = new(2027, 7, 10, 9, 0, 0, TimeSpan.FromHours(-4));

    private static readonly string[] FirstNames =
        ["Christopher", "Malcolm", "Joel", "Benjamin", "Quentin", "Terrence", "Harold", "Edwin", "Elliott", "Damon"];

    private static readonly string[] LastNames =
        ["Vandermeulen", "Meadowcroft", "Zellwood", "Underhill", "Halloway", "Foxglen", "Maplethorpe", "Thornbury",
            "Harrowgate", "Lakeworth", "Stonebridge"];

    /// <summary>A long made-up name, the same each time for one bowler number.</summary>
    public static (string FirstName, string LastName) NameOf(int bowler)
        => (FirstNames[bowler % FirstNames.Length], LastNames[bowler % LastNames.Length]);

    /// <summary>The reading of a cut, with a made-up name for every bowler and squads four hours apart.</summary>
    internal static FinalsCutReading Create(
        FinalsCut? cut = null,
        DateOnly? startDate = null,
        TournamentType? tournamentType = null,
        IReadOnlyList<string>? poolNames = null,
        IReadOnlyDictionary<Ulid, Name>? names = null,
        IReadOnlyList<string>? poolColors = null)
    {
        cut ??= FinalsCutFactory.Create();
        names ??= Enumerable.Range(1, 1000).ToDictionary(
            FinalsCutFieldFactory.Id,
            bowler => NameFactory.Create(firstName: NameOf(bowler).FirstName, lastName: NameOf(bowler).LastName));

        return new(
            tournamentType ?? TournamentType.Singles,
            startDate ?? ValidStartDate,
            cut,
            names,
            cut.Squads.Select((squad, index) => (squad.SquadId, index))
                .ToDictionary(x => x.SquadId, x => ValidSquadStart.AddHours(4 * x.index)),
            poolNames ?? [.. Enumerable.Range(1, cut.Pools.Count).Select(pool => "Side cut " + pool)],
            poolColors ?? [.. Enumerable.Repeat(ValidPoolColor, cut.Pools.Count)]);
    }

    internal static FinalsCutReading Bogus(int entries, int? seed = null)
        => Create(cut: FinalsCutFactory.Bogus(entries, seed));
}