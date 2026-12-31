using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetPrizeList;

internal sealed class GetPrizeListQueryHandler(AppDbContext appDbContext, PrizeListReader reader)
    : IQueryHandler<GetPrizeListQuery, ErrorOr<PrizeListDto>>
{
    public async Task<ErrorOr<PrizeListDto>> HandleAsync(GetPrizeListQuery query, CancellationToken cancellationToken)
    {
        var read = await reader.ReadAsync(query.TournamentId, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        var data = read.Value;
        // Built on each access, so once here.
        var minors = data.Minors;
        var suggestions = data.IsOpen
            ? SidePrizeSuggester.Suggest(data.Suggestion, minors)
            : new SidePrizeSuggestions([], []);

        // Until the first save the page shows what is suggested.
        var shown = data.SavedPrizes ?? suggestions.Prizes;
        var model = PrizeListModelBuilder.Build(data, shown);

        var results = data.Results.ToDictionary(r => r.BowlerId);

        var copies = await appDbContext.TournamentArtifacts
            .AsNoTracking()
            .Where(a => a.TournamentId == query.TournamentId && a.PrizeListCopy != null)
            .Select(a => new { a.PrizeListCopy, a.Id, a.AddedAtUtc, a.SourceFingerprint })
            .ToListAsync(cancellationToken);

        SavedCopyDto? Copy(PrizeListCopy copy)
            => copies.Find(c => c.PrizeListCopy == copy) is { } saved
                ? new(saved.Id.ToString(), saved.AddedAtUtc,
                    data.SavedPrizes is null || saved.SourceFingerprint != PrizeListModelBuilder.Fingerprint(model, copy))
                : null;

        var savedPrizes = data.SavedPrizes ?? [];
        var totals = data.Suggestion.Order.ToDictionary(p => new BowlerId(p.Id.ToString()), p => p.Total);

        PrizeBowlerDto Bowler(BowlerId id, bool removed) => new(
            id.ToString(),
            data.Bowlers[id].Name.ToDisplayName(),
            minors.Contains(id)
                || (results.GetValueOrDefault(id)?.IsScholarship ?? false)
                || savedPrizes.Any(p => p.BowlerId == id && p.IsScholarship),
            totals.TryGetValue(id, out var total) ? total : null,
            removed);

        var bowlers = data.TournamentBowlerIds
            .Union(savedPrizes.Where(p => p.Kind != SidePrizeKind.UnusedEntry).Select(p => p.BowlerId))
            .Select(id => Bowler(id, !data.TournamentBowlerIds.Contains(id)))
            .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var holders = data.UnusedEntryHolderIds
            .Union(savedPrizes.Where(p => p.Kind == SidePrizeKind.UnusedEntry).Select(p => p.BowlerId))
            .Select(id => Bowler(id, !data.UnusedEntryHolderIds.Contains(id)))
            .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        List<TitleWinnerDto> titleWinners = !data.TitleEligible
            ? []
            : [.. data.Results
                .Where(r => r.Place == 1)
                .Select(r => data.HeldEntries.GetValueOrDefault(r.BowlerId) is { } held
                    ? new TitleWinnerDto(r.BowlerId.ToString(), held.TournamentName, held.EndDate)
                    : new TitleWinnerDto(r.BowlerId.ToString(), null, null))];

        return new PrizeListDto
        {
            IsOpen = data.IsOpen,
            TournamentType = data.TournamentType.Name,
            TeamSize = data.TournamentType.TeamSize,
            SavedAtUtc = data.SavedAtUtc,
            SidePrizes = [.. savedPrizes.Select(ToDto)],
            Suggestions = [.. suggestions.Prizes.Select(ToDto)],
            SideCutCandidates =
            [
                .. suggestions.Candidates.Select(c => new SideCutCandidateDto(c.BowlerId.ToString(), c.Total, c.SideCutName))
            ],
            Bowlers = bowlers,
            UnusedEntryHolders = holders,
            PlacePrizes =
            [
                .. model.Places.Select(p => new PlacePrizeDto(
                    p.Place, p.BowlerId.ToString(), p.Name, p.QualifyingTotal, p.Points, p.PlaceMoney,
                    results[p.BowlerId].PrizeMoney, p.TitleEntryCash, p.ChampionsEntry, p.IsScholarship))
            ],
            PublicCopy = Copy(PrizeListCopy.Public),
            UsbcCopy = Copy(PrizeListCopy.Usbc),
            TitleEligible = data.TitleEligible,
            HighSideCutTotal = data.HighSideCutTotal,
            DefaultTitleEntryCash = data.TitleCashAmount,
            UnusedEntryAmount = data.UnusedEntryAmount,
            TitleWinners = titleWinners
        };
    }

    private static SidePrizeDto ToDto(SidePrizeDefinition prize)
        => new(prize.Kind.Name, prize.BallReason?.Name, prize.BowlerId.ToString(), prize.Amount, prize.IsScholarship);
}