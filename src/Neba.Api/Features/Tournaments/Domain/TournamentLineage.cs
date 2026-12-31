using ErrorOr;

using Neba.Api.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What NEBA owes the bowling center for one tournament: the amounts and the official figures.</summary>
public sealed class TournamentLineage : AggregateRoot
{
    /// <summary>The trophy donation until staff change or clear it.</summary>
    public const decimal DefaultTrophyDonation = 50m;
    /// <summary>The highest lineage rate.</summary>
    public const decimal MaximumRate = 99.99m;
    /// <summary>The largest trophy donation.</summary>
    public const decimal MaximumDonation = 9999.99m;
    /// <summary>The most finals games that can be typed.</summary>
    public const int MaximumFinalsGames = 999;

    private TournamentLineage() { }

    /// <summary>The lineage's ID.</summary>
    public TournamentLineageId Id { get; private init; }
    /// <summary>The tournament it belongs to.</summary>
    public TournamentId TournamentId { get; private init; }
    /// <summary>The price of one game for one bowler.</summary>
    public decimal? LineageRate { get; private set; }
    /// <summary>What the center gives back toward trophies.</summary>
    public decimal? TrophyDonation { get; private set; }
    /// <summary>The finals games typed where the website cannot work them out.</summary>
    public int? TypedFinalsGames { get; private set; }
    /// <summary>The figures last made official; null until then.</summary>
    public LineageFigures? Official { get; private set; }

    /// <summary>A new lineage with no rate.</summary>
    public static TournamentLineage Create(TournamentId tournamentId)
        => new()
        {
            Id = TournamentLineageId.New(),
            TournamentId = tournamentId,
            TrophyDonation = DefaultTrophyDonation
        };

    internal ErrorOr<Updated> SetAmounts(
        decimal? rate, decimal? donation, int? typedFinalsGames, bool canTypeFinalsGames)
    {
        if (rate is <= 0 or > MaximumRate)
        {
            return TournamentLineageErrors.RateOutOfRange;
        }

        if (donation is < 0 or > MaximumDonation)
        {
            return TournamentLineageErrors.DonationOutOfRange;
        }

        if (typedFinalsGames is < 0 or > MaximumFinalsGames)
        {
            return TournamentLineageErrors.FinalsGamesOutOfRange;
        }

        // The page sends back what is stored, so only a new number is refused. Clearing is always allowed.
        if (typedFinalsGames is not null && typedFinalsGames != TypedFinalsGames && !canTypeFinalsGames)
        {
            return TournamentLineageErrors.FinalsGamesNotTyped;
        }

        (LineageRate, TrophyDonation, TypedFinalsGames) = (rate, donation, typedFinalsGames);
        return Result.Updated;
    }

    // The figures without their file. The writer needs them to print before anything is recorded.
    internal ErrorOr<LineageFigures> PrepareOfficial(LineageGames games, bool acceptsProjected, DateTimeOffset now)
    {
        if (LineageRate is not { } rate)
        {
            return TournamentLineageErrors.NoRate;
        }

        if (games.QualifyingGames is not { } qualifying)
        {
            return TournamentLineageErrors.SquadGamesUnknown;
        }

        if (games.FinalsGames is not { } finals)
        {
            return TournamentLineageErrors.FinalsGamesUnknown;
        }

        return !games.IsFinal && !acceptsProjected
            ? TournamentLineageErrors.ProjectedNotAccepted
            : new LineageFigures
            {
                Entries = games.Entries,
                GamesPerSquad = games.GamesPerSquad,
                GamesNotFinished = games.GamesNotFinished,
                QualifyingGames = qualifying,
                FinalsGames = finals,
                TotalGames = qualifying + finals,
                Rate = rate,
                TrophyDonation = TrophyDonation,
                IncludesProjection = !games.IsFinal,
                MadeAtUtc = now
            };
    }

    internal void RecordOfficial(LineageFigures figures, TournamentArtifactId artifactId)
        => Official = figures with { ArtifactId = artifactId };
}
