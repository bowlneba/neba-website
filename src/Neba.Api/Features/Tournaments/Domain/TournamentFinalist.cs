using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One competitor in a tournament's finals.</summary>
public sealed class TournamentFinalist
{
    /// <summary>Unique identifier.</summary>
    public required TournamentFinalistId Id { get; init; }
    /// <summary>The bowler.</summary>
    public required BowlerId BowlerId { get; init; }
    internal Bowler Bowler { get; init; } = null!;
    /// <summary>Finals seed; null when unknown.</summary>
    public int? Seed { get; private set; }

    internal static ErrorOr<TournamentFinalist> Create(BowlerId bowlerId, int? seed)
        => seed < 1
            ? MatchPlayErrors.SeedInvalid(bowlerId, seed.Value)
            : new TournamentFinalist { Id = TournamentFinalistId.New(), BowlerId = bowlerId, Seed = seed };

    internal ErrorOr<Updated> SetSeed(int? seed)
    {
        if (seed < 1)
        {
            return MatchPlayErrors.SeedInvalid(BowlerId, seed.Value);
        }

        Seed = seed;
        return Result.Updated;
    }
}