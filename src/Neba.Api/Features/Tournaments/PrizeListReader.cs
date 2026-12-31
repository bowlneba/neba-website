using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.Api.Features.Tournaments;

internal sealed record PrizeListBowler(Name Name, Gender? Gender, DateOnly? DateOfBirth, string? UsbcId);

internal sealed record PrizeListResult(BowlerId BowlerId, int Place, decimal PrizeMoney, int Points, bool IsScholarship);

/// <summary>Everything the prize list page and its printed copies are made from.</summary>
internal sealed record PrizeListData(
    TournamentId TournamentId, string TournamentName, string? CenterName, DateOnly StartDate, DateOnly EndDate,
    TournamentType TournamentType, TournamentStatus Status, DateTimeOffset? ResultsRecordedAt, bool TitleEligible,
    int? Entries, int Finalists, IReadOnlyList<string> LanePatterns,
    IReadOnlyDictionary<BowlerId, PinTotal> PinTotals,
    IReadOnlyList<PrizeListResult> Results,
    IReadOnlyDictionary<BowlerId, PrizeListBowler> Bowlers,
    IReadOnlySet<BowlerId> TournamentBowlerIds,
    IReadOnlySet<BowlerId> UnusedEntryHolderIds,
    SuggestionInput Suggestion,
    DateTimeOffset? SavedAtUtc,
    IReadOnlyList<SidePrizeDefinition>? SavedPrizes,
    decimal? HighSideCutTotal,
    decimal? TitleCashAmount,
    decimal? UnusedEntryAmount,
    IReadOnlyDictionary<BowlerId, HeldEntry> HeldEntries)
{
    public bool IsOpen => TournamentPrizeList.IsOpen(Status, ResultsRecordedAt);

    /// <summary>Under 18 when the tournament ends.</summary>
    public IReadOnlySet<BowlerId> Minors
        => Bowlers.Where(b => b.Value.DateOfBirth is { } born && born.AddYears(18) > EndDate)
            .Select(b => b.Key).ToHashSet();

    public SidePrizeFacts ToFacts() => new(
        TournamentType, Status, ResultsRecordedAt, EndDate, TitleEligible, TournamentBowlerIds,
        Results.Where(r => r.Place == 1).Select(r => r.BowlerId).ToHashSet(),
        UnusedEntryHolderIds,
        Bowlers.ToDictionary(b => b.Key, b => b.Value.DateOfBirth));
}

/// <summary>Reads a tournament's prize list, for the page and the printed copies.</summary>
internal sealed class PrizeListReader(
    AppDbContext appDbContext,
    QualifyingFieldReader fieldReader,
    FinalsCutReader cutReader,
    BowlerTitlesReader titlesReader,
    TournamentEntryCountReader entryCountReader,
    FinalsMatchPlayReader matchPlayReader)
{
    public async Task<ErrorOr<PrizeListData>> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var found = await fieldReader.ReadTournamentAsync(id, cancellationToken);

        if (found.IsError)
        {
            return found.Errors;
        }

        var tournament = found.Value;

        var header = await appDbContext.Tournaments
            .AsNoTracking()
            // A past tournament's center may have closed since.
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.Name,
                CenterName = t.BowlingCenter != null ? t.BowlingCenter.Name : null,
                t.EndDate,
                t.TitleEligible,
                t.ResultsRecordedAt,
                t.EntryFee,
                Results = t.Results
                    .Select(r => new PrizeListResult(r.BowlerId, r.Place, r.PrizeMoney, r.Points, r.IsScholarship))
                    .ToList(),
                FinalistIds = t.Finalists.Select(f => f.BowlerId).ToList(),
                Patterns = t.OilPatterns.Select(p => new { p.OilPattern.Name, p.OilPattern.Length }).ToList()
            })
            .SingleAsync(cancellationToken);

        var field = await fieldReader.ReadFieldAsync(tournament, cancellationToken);
        var (order, sideCutNames, sideCutOnly) = await ReadQualifyingAsync(tournament, field, cancellationToken);

        var previousChampionsEnd = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.TournamentType == TournamentType.TournamentOfChampions
                && t.Status != TournamentStatus.Cancelled
                && t.EndDate < header.EndDate)
            .MaxAsync(t => (DateOnly?)t.EndDate, cancellationToken);

        // The latest Champions on the website, which may still be to come.
        var titleCashAmount = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.TournamentType == TournamentType.TournamentOfChampions && t.Status != TournamentStatus.Cancelled)
            .OrderByDescending(t => t.StartDate)
            .Select(t => (decimal?)t.EntryFee)
            .FirstOrDefaultAsync(cancellationToken);

        var winners = header.Results.Where(r => r.Place == 1).Select(r => r.BowlerId).ToList();
        var titles = await titlesReader.LoadAsync(winners, cancellationToken);
        HashSet<BowlerId> cashTitleIds = header.TitleEligible
            ? [.. winners.Where(w => ChampionsEntry.PaysCash(
                tournament.TournamentType, titles[w], previousChampionsEnd, header.EndDate))]
            : [];

        var isChampions = tournament.TournamentType == TournamentType.TournamentOfChampions;

        // Holders of an entry who did not bowl this one.
        HashSet<BowlerId> unused = [];
        if (isChampions)
        {
            var holders = await titlesReader.LoadWinnersAsync(previousChampionsEnd, tournament.StartDate, cancellationToken);
            unused = [.. holders.Except(header.Results.Select(r => r.BowlerId))];
        }

        var heldEntries = header.TitleEligible && !isChampions
            ? await titlesReader.LoadHeldEntriesAsync(winners, previousChampionsEnd, header.EndDate, cancellationToken)
            : new Dictionary<BowlerId, HeldEntry>();

        HashSet<BowlerId> tournamentBowlerIds =
        [
            .. header.Results.Select(r => r.BowlerId),
            .. field.Bowlers.Keys.Select(ToBowlerId),
            .. header.FinalistIds
        ];

        var saved = await appDbContext.TournamentPrizeLists
            .AsNoTracking()
            .Include(l => l.SidePrizes)
            .SingleOrDefaultAsync(l => l.TournamentId == id, cancellationToken);

        IReadOnlyList<SidePrizeDefinition>? savedPrizes = saved is null
            ? null
            : [.. saved.SidePrizes.Select(p => new SidePrizeDefinition(
                p.Kind, p.BallReason, p.BowlerId, p.Amount, p.IsScholarship))];

        var bowlerIds = tournamentBowlerIds
            .Union(unused)
            .Union(savedPrizes?.Select(p => p.BowlerId) ?? [])
            .ToList();
        var bowlers = await appDbContext.Bowlers
            .AsNoTracking()
            .Where(b => bowlerIds.Contains(b.Id))
            .Select(b => new { b.Id, b.Name, b.Gender, b.DateOfBirth, b.UsbcId })
            .ToListAsync(cancellationToken);

        var suggestion = new SuggestionInput(
            tournament.TournamentType,
            order,
            [.. header.Results.Select(r => new SuggestionResult(r.BowlerId, r.Place, r.PrizeMoney))],
            header.FinalistIds.ToHashSet(),
            sideCutOnly,
            sideCutNames,
            header.TitleEligible,
            cashTitleIds,
            titleCashAmount,
            savedPrizes);

        return new PrizeListData(
            id,
            header.Name,
            header.CenterName,
            tournament.StartDate,
            header.EndDate,
            tournament.TournamentType,
            tournament.Status,
            header.ResultsRecordedAt,
            header.TitleEligible,
            await entryCountReader.ReadAsync(id, cancellationToken),
            header.FinalistIds.Count / tournament.TournamentType.TeamSize,
            [.. header.Patterns.OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => $"{p.Name}, {p.Length} ft")],
            await ReadPinTotalsAsync(id, field, cancellationToken),
            header.Results,
            bowlers.ToDictionary(b => b.Id, b => new PrizeListBowler(b.Name, b.Gender, b.DateOfBirth, b.UsbcId)),
            tournamentBowlerIds,
            unused,
            suggestion,
            saved?.SavedAtUtc,
            savedPrizes,
            saved?.HighSideCutTotal,
            titleCashAmount,
            isChampions ? header.EntryFee : null,
            heldEntries);
    }

    private static BowlerId ToBowlerId(Ulid id) => new(id.ToString());

    // The seeding order, each bowler's side cut and who reached the finals only through one.
    private async Task<(IReadOnlyList<QualifyingPerformance> Order, Dictionary<BowlerId, string> SideCutNames,
        HashSet<BowlerId> SideCutOnly)> ReadQualifyingAsync(
        QualifyingTournament tournament, QualifyingField field, CancellationToken cancellationToken)
    {
        Dictionary<BowlerId, string> sideCutNames = [];

        // Team events have no squad cut calculator yet.
        if (tournament.TournamentType.TeamSize > 1)
        {
            return ([], sideCutNames, []);
        }

        var nameIndex = field.NameOrder.Select((bowler, index) => (bowler, index)).ToDictionary(x => x.bowler, x => x.index);
        var order = QualifyingOrder.Rank(
            SquadCutCalculatorFactory.For(tournament.TournamentType)
                .Calculate(field.Squads, tournament.GamesPerSquad, cutRatio: null),
            nameIndex);

        var sideCuts = await fieldReader.ReadSideCutsAsync(tournament, cancellationToken);
        var starts = tournament.Squads.ToDictionary(s => s.Id, s => s.BowlingDateTimeUtc);

        foreach (var performance in order)
        {
            var bowler = field.Bowlers[performance.Id];
            // Ages count on the day the squad bowls.
            var placement = SideCutPlacement.Place(
                sideCuts, bowler.Gender, bowler.DateOfBirth, EasternTimeZone.DateOf(starts[performance.SquadId]));

            if (placement.SideCutId is { } sideCutId)
            {
                sideCutNames[ToBowlerId(performance.Id)] = sideCuts.First(s => s.SideCutId == sideCutId).SideCut.Name;
            }
        }

        // No cut (no rule, no ratio) only means the roll call rule cannot apply.
        var cut = await cutReader.ReadAsync(tournament, cancellationToken);
        HashSet<BowlerId> sideCutOnly = cut.IsError
            ? []
            : [.. cut.Value.Cut.Pools.SelectMany(p => p.Bowlers)
                .Where(b => b.Mark == FinalsPoolMark.SideCutOnly)
                .Select(b => ToBowlerId(b.CompetitorId))];

        return (order, sideCutNames, sideCutOnly);
    }

    // Every game bowled: all squads, re-entries and unfinished ones too, plus match play. No roll-offs.
    private async Task<Dictionary<BowlerId, PinTotal>> ReadPinTotalsAsync(
        TournamentId id, QualifyingField field, CancellationToken cancellationToken)
    {
        var matchPlay = await matchPlayReader.ReadAsync(id, cancellationToken);

        var qualifyingGames = field.Squads
            .SelectMany(s => s.Scored)
            .SelectMany(c => c.Games.Select(g => (Bowler: c.CompetitorId, g.Score)));
        var matchGames = matchPlay.Matches
            .SelectMany(m => m.Competitors)
            .SelectMany(c => c.Games.Select(score => (Bowler: c.BowlerId, Score: score)));

        return qualifyingGames.Concat(matchGames)
            .GroupBy(g => g.Bowler, g => g.Score)
            .ToDictionary(g => ToBowlerId(g.Key), g => new PinTotal(g.Count(), g.Sum()));
    }
}
