using ErrorOr;

using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The side prizes staff saved for one tournament.</summary>
public sealed class TournamentPrizeList : AggregateRoot
{
    private readonly List<TournamentSidePrize> _sidePrizes = [];

    private TournamentPrizeList() { }

    /// <summary>The list's ID.</summary>
    public TournamentPrizeListId Id { get; private init; }
    /// <summary>The tournament the list belongs to.</summary>
    public TournamentId TournamentId { get; private init; }
    /// <summary>When the list was last saved.</summary>
    public DateTimeOffset SavedAtUtc { get; private set; }

    /// <summary>The high side cut prize before it is split; null when nobody has it.</summary>
    public decimal? HighSideCutTotal { get; private set; }

    /// <summary>The saved prizes.</summary>
    public IReadOnlyCollection<TournamentSidePrize> SidePrizes => _sidePrizes;

    /// <summary>Each winner's share, rounded up to a whole dollar.</summary>
    public static decimal Share(decimal total, int winners) => decimal.Ceiling(total / winners);

    /// <summary>A new, unsaved list.</summary>
    public static TournamentPrizeList Create(TournamentId tournamentId)
        => new() { Id = TournamentPrizeListId.New(), TournamentId = tournamentId };

    /// <summary>Whether prizes can be entered: completed or truncated, with results.</summary>
    public static bool IsOpen(TournamentStatus status, DateTimeOffset? resultsRecordedAt)
        => (status == TournamentStatus.Completed || status == TournamentStatus.Truncated)
            && resultsRecordedAt is not null;

    internal ErrorOr<Success> ReplaceSidePrizes(
        IReadOnlyCollection<SidePrizeDefinition> definitions, decimal? highSideCutTotal, SidePrizeFacts facts,
        DateTimeOffset now)
    {
        if (!IsOpen(facts.Status, facts.ResultsRecordedAt))
        {
            return TournamentPrizeListErrors.NotOpen;
        }

        var split = SplitHighSideCut(definitions, highSideCutTotal);
        if (split.IsError)
        {
            return split.Errors;
        }

        definitions = split.Value;

        var checkedList = Check(definitions, facts);
        if (checkedList.IsError)
        {
            return checkedList.Errors;
        }

        var teamEvent = facts.TournamentType.TeamSize > 1;

        // Built in full before anything changes, so a refusal leaves the list as it was.
        var next = CreatePrizes(definitions, teamEvent);
        if (next.IsError)
        {
            return next.Errors;
        }

        var before = WinningsCash();

        Apply(definitions, next.Value, teamEvent);

        SavedAtUtc = now;
        HighSideCutTotal = definitions.Any(d => d.Kind == SidePrizeKind.HighSideCut) ? highSideCutTotal : null;

        if (!before.SequenceEqual(WinningsCash()))
        {
            AddDomainEvent(new SidePrizeCashChanged { TournamentId = TournamentId });
        }

        return Result.Success;
    }

    // High side cut rows arrive with no amount; the total is split here.
    private static ErrorOr<IReadOnlyCollection<SidePrizeDefinition>> SplitHighSideCut(
        IReadOnlyCollection<SidePrizeDefinition> definitions, decimal? highSideCutTotal)
    {
        var winners = definitions.Count(d => d.Kind == SidePrizeKind.HighSideCut);
        if (winners == 0)
        {
            return ErrorOrFactory.From(definitions);
        }

        if (highSideCutTotal is not > 0)
        {
            return TournamentPrizeListErrors.AmountRequired;
        }

        var share = Share(highSideCutTotal.Value, winners);
        if (share > TournamentSidePrize.MaximumAmount)
        {
            return TournamentPrizeListErrors.ShareTooLarge;
        }

        return ErrorOrFactory.From<IReadOnlyCollection<SidePrizeDefinition>>(
            [.. definitions.Select(d => d.Kind == SidePrizeKind.HighSideCut ? d with { Amount = share } : d)]);
    }

    private static ErrorOr<List<TournamentSidePrize>> CreatePrizes(
        IReadOnlyCollection<SidePrizeDefinition> definitions, bool teamEvent)
    {
        var prizes = new List<TournamentSidePrize>(definitions.Count);

        foreach (var definition in definitions)
        {
            var created = TournamentSidePrize.Create(definition, teamEvent);
            if (created.IsError)
            {
                return created.Errors;
            }

            prizes.Add(created.Value);
        }

        return prizes;
    }

    // Rows that stay keep their id, so change history reads as an edit and no unique key is reused.
    private void Apply(
        IReadOnlyCollection<SidePrizeDefinition> definitions, List<TournamentSidePrize> next, bool teamEvent)
    {
        _sidePrizes.RemoveAll(old => !definitions.Any(d => Same(old, d)));
        foreach (var (definition, created) in definitions.Zip(next))
        {
            var existing = _sidePrizes.Find(p => Same(p, definition));
            if (existing is null)
            {
                _sidePrizes.Add(created);
            }
            else
            {
                existing.Set(definition, teamEvent);
            }
        }
    }

    private static bool Same(TournamentSidePrize prize, SidePrizeDefinition d)
        => prize.BowlerId == d.BowlerId && prize.Kind == d.Kind && prize.BallReason == d.BallReason;

    private List<(string Bowler, int Kind, decimal Amount)> WinningsCash()
        => [.. _sidePrizes
            .Where(p => p.CountsAsEarnings)
            .Select(p => (p.BowlerId.ToString(), p.Kind.Value, p.Amount ?? 0m))
            .Order()];

    private static ErrorOr<Success> Check(IReadOnlyCollection<SidePrizeDefinition> definitions, SidePrizeFacts facts)
    {
        var type = facts.TournamentType;

        if (definitions.DistinctBy(d => (d.BowlerId, d.Kind, d.BallReason)).Count() != definitions.Count)
        {
            return TournamentPrizeListErrors.Duplicate;
        }

        if (definitions.Count(d => d.Kind == SidePrizeKind.HighQualifier) > type.TeamSize)
        {
            return TournamentPrizeListErrors.TooManyHighQualifiers;
        }

        foreach (var d in definitions)
        {
            var checkedPrize = CheckBowler(d, facts)
                .Then(_ => CheckKind(d, type))
                .Then(_ => CheckMoney(d, facts));

            if (checkedPrize.IsError)
            {
                return checkedPrize.Errors;
            }
        }

        return Result.Success;
    }

    private static ErrorOr<Success> CheckBowler(SidePrizeDefinition d, SidePrizeFacts facts)
    {
        // An unused entry goes to a holder who did not bowl, so they are not one of this tournament's bowlers.
        if (d.Kind != SidePrizeKind.UnusedEntry)
        {
            return facts.BowlerIds.Contains(d.BowlerId) ? Result.Success : TournamentPrizeListErrors.NotInTournament;
        }

        if (facts.TournamentType != TournamentType.TournamentOfChampions)
        {
            return TournamentPrizeListErrors.UnusedEntryOnlyAtChampions;
        }

        return facts.UnusedEntryHolderIds.Contains(d.BowlerId)
            ? Result.Success
            : TournamentPrizeListErrors.NoUnusedEntry;
    }

    private static ErrorOr<Success> CheckKind(SidePrizeDefinition d, TournamentType type)
    {
        if (d.Kind == SidePrizeKind.HighSideCut && type.TeamSize > 1)
        {
            return TournamentPrizeListErrors.NoSideCutsInTeamEvents;
        }

        if (d.Kind == SidePrizeKind.Ball && type.TeamSize > 2)
        {
            return TournamentPrizeListErrors.NoBalls;
        }

        if (d.BallReason == BallPrizeReason.Raffle && type.TeamSize == 2)
        {
            return TournamentPrizeListErrors.NoRaffleInDoubles;
        }

        return Result.Success;
    }

    private static ErrorOr<Success> CheckMoney(SidePrizeDefinition d, SidePrizeFacts facts)
    {
        if (d.Kind == SidePrizeKind.TitleEntryCash
            && (!facts.TitleEligible || !facts.FirstPlaceIds.Contains(d.BowlerId)))
        {
            return TournamentPrizeListErrors.TitleCashNeedsTitle;
        }

        // The same rule as the tax earnings page.
        if (d.IsScholarship && !TournamentResult.AllowsScholarship(
                facts.DatesOfBirth.GetValueOrDefault(d.BowlerId), facts.EndDate.Year))
        {
            return TournamentResultErrors.ScholarshipNotAllowed;
        }

        return Result.Success;
    }
}
