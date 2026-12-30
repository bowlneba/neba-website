using System.Buffers.Binary;

using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.TestFactory.Tournaments;

/// <summary>One bowler's entry in a test squad. A null total is paid and not yet bowled.</summary>
public sealed record FinalsEntrySpec
{
    public FinalsEntrySpec(int bowler, int? total = null, params bool?[] fits)
    {
        ArgumentNullException.ThrowIfNull(fits);
        (Bowler, Total, Fits) = (bowler, total, fits);
    }

    public int Bowler { get; }

    public int? Total { get; }

    /// <summary>Whether the entry fits each side cut pool; a pool left out is one it does not fit.</summary>
    public IReadOnlyList<bool?> Fits { get; }
}

public static class FinalsCutFieldFactory
{
    public const decimal ValidSquadCutRatio = 6m;
    public const decimal ValidFinalsRatio = 5m;

    /// <summary>The same id each time for one bowler number, so a test can name who it expects.</summary>
    public static Ulid Id(int bowler)
    {
        Span<byte> bytes = stackalloc byte[16];
        BinaryPrimitives.WriteInt32BigEndian(bytes[12..], bowler);
        return new Ulid(bytes);
    }

    internal static FinalsCutField Create(
        IReadOnlyList<IReadOnlyList<FinalsEntrySpec>>? squads = null,
        decimal? squadCutRatio = null,
        decimal? finalsRatio = ValidFinalsRatio,
        IReadOnlyList<int>? poolRatios = null)
    {
        squads ??= [[.. Enumerable.Range(1, 24).Select(bowler => new FinalsEntrySpec(bowler, 1000 - bowler))]];
        poolRatios ??= [];
        var ratio = squadCutRatio ?? ValidSquadCutRatio;

        // Bowler number order stands in for name order.
        var nameOrder = squads.SelectMany(squad => squad).Select(entry => entry.Bowler).Distinct().Order()
            .Select(Id).ToList();

        var fields = squads.Select(squad => new SquadField(
            SquadId.New(),
            [.. squad.Where(e => e.Total is null).Select(e => Id(e.Bowler))],
            [.. squad.Where(e => e.Total is not null).OrderBy(e => e.Bowler)
                .Select(e => new CompetitorGames(Id(e.Bowler), [new GameScore(1, e.Total!.Value)]))]))
            .ToList();

        var standings = new IndividualSquadCutCalculator().Calculate(fields, gamesPerSquad: 1, ratio);

        return new FinalsCutField(
            [.. squads.Select((squad, index) => new FinalsCutSquad(
                standings[index],
                [.. squad.Select(e => new FinalsCutEntry(
                    Id(e.Bowler),
                    [.. Enumerable.Range(0, poolRatios.Count).Select(pool => pool < e.Fits.Count ? e.Fits[pool] : false)]))]))],
            ratio,
            finalsRatio,
            poolRatios,
            nameOrder);
    }

    internal static FinalsCutField Bogus(int entries, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Create([[.. Enumerable.Range(1, entries)
            .Select(bowler => new FinalsEntrySpec(bowler, faker.Random.Int(800, 1300)))]]);
    }
}
