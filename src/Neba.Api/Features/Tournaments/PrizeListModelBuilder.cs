using System.Security.Cryptography;
using System.Text.Json;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

internal sealed record PinTotal(int Games, int Pins);

internal sealed record PrizeListPlaceRow(
    int Place, BowlerId BowlerId, string Name, string LegalName, string? UsbcId, int? QualifyingTotal, int Points,
    decimal PlaceMoney, decimal? TitleEntryCash, bool ChampionsEntry, bool IsScholarship,
    PinTotal? Played);      // every game bowled; null without scores

internal sealed record PrizeListSideRow(
    string Kind, string? BallReason, BowlerId BowlerId, string Name, string LegalName, string? UsbcId, int? QualifyingTotal,
    string? SideCutName, decimal? Amount, bool IsScholarship);

internal sealed record PrizeListModel(
    string TournamentName, string? CenterName, DateOnly StartDate, DateOnly EndDate, int? Entries, int Finalists,
    IReadOnlyList<string> LanePatterns,
    IReadOnlyList<PrizeListPlaceRow> Places, IReadOnlyList<PrizeListSideRow> SidePrizes);

/// <summary>Turns a tournament's data and side prizes into the lines a prize list prints.</summary>
internal static class PrizeListModelBuilder
{
    public static PrizeListModel Build(PrizeListData data, IReadOnlyCollection<SidePrizeDefinition> prizes)
    {
        var totals = data.Suggestion.Order.ToDictionary(p => new BowlerId(p.Id.ToString()), p => p.Total);
        var oneBowler = data.TournamentType.TeamSize == 1;

        return new(data.TournamentName, data.CenterName, data.StartDate, data.EndDate, data.Entries,
            data.Finalists, data.LanePatterns,
            PlaceRows(data, prizes, totals, oneBowler),
            SideRows(data, prizes, totals, oneBowler));
    }

    private static List<PrizeListPlaceRow> PlaceRows(
        PrizeListData data, IReadOnlyCollection<SidePrizeDefinition> prizes,
        Dictionary<BowlerId, int> totals, bool oneBowler)
    {
        var highQualifiers = prizes.Where(p => p.Kind == SidePrizeKind.HighQualifier)
            .ToDictionary(p => p.BowlerId, p => p.Amount ?? 0m);
        var titleCash = prizes.Where(p => p.Kind == SidePrizeKind.TitleEntryCash)
            .ToDictionary(p => p.BowlerId, p => p.Amount);

        return [.. data.Results
            .Where(r => r.PrizeMoney > 0 || (data.TitleEligible && r.Place == 1))
            .Select(r =>
            {
                var cash = titleCash.GetValueOrDefault(r.BowlerId);
                var money = r.PrizeMoney
                    - highQualifiers.GetValueOrDefault(r.BowlerId)
                    - (oneBowler ? cash ?? 0m : 0m);

                return new PrizeListPlaceRow(
                    r.Place, r.BowlerId,
                    data.Bowlers[r.BowlerId].Name.ToDisplayName(),
                    data.Bowlers[r.BowlerId].Name.ToLegalName(),
                    data.Bowlers[r.BowlerId].UsbcId,
                    totals.TryGetValue(r.BowlerId, out var total) ? total : null,
                    r.Points,
                    Math.Max(money, 0m),
                    // A team's cash has its own side line.
                    oneBowler ? cash : null,
                    data.TitleEligible && r.Place == 1 && cash is null,
                    r.IsScholarship,
                    data.PinTotals.GetValueOrDefault(r.BowlerId));
            })
            .OrderBy(r => r.Place).ThenBy(r => r.Name, StringComparer.Ordinal)];
    }

    private static List<PrizeListSideRow> SideRows(
        PrizeListData data, IReadOnlyCollection<SidePrizeDefinition> prizes,
        Dictionary<BowlerId, int> totals, bool oneBowler)
    {
        var results = data.Results.ToDictionary(r => r.BowlerId);

        return [.. prizes
            .Where(p => !(oneBowler && p.Kind == SidePrizeKind.TitleEntryCash))
            .Select(p => new PrizeListSideRow(
                p.Kind.Name, p.BallReason?.Name, p.BowlerId,
                data.Bowlers[p.BowlerId].Name.ToDisplayName(),
                data.Bowlers[p.BowlerId].Name.ToLegalName(),
                data.Bowlers[p.BowlerId].UsbcId,
                totals.TryGetValue(p.BowlerId, out var total) ? total : null,
                p.Kind == SidePrizeKind.HighSideCut
                    ? data.Suggestion.SideCutNames.GetValueOrDefault(p.BowlerId) : null,
                p.Amount,
                p.Kind == SidePrizeKind.HighQualifier
                    ? results.GetValueOrDefault(p.BowlerId)?.IsScholarship ?? false
                    : p.IsScholarship))
            .OrderBy(p => SidePrizeKind.FromName(p.Kind).Value)
            .ThenBy(p => p.BallReason, StringComparer.Ordinal)
            .ThenBy(p => p.Name, StringComparer.Ordinal)];
    }

    /// <summary>A hash of what a copy prints. The public copy prints no member IDs, so they do not count there.</summary>
    public static string Fingerprint(PrizeListModel model, PrizeListCopy copy)
    {
        // Each copy hashes only what it prints: USBC has pins and games, public has qualifying and points.
        var printed = copy == PrizeListCopy.Usbc ? model with
        {
            Places = [.. model.Places.Select(p => p with { QualifyingTotal = null, Points = 0 })],
            SidePrizes = [.. model.SidePrizes.Where(p => SidePrizeKind.FromName(p.Kind) != SidePrizeKind.Ball)]
        } : model with
        {
            Places = [.. model.Places.Select(p => p with { UsbcId = null, Played = null })],
            SidePrizes = [.. model.SidePrizes.Select(p => p with { UsbcId = null })]
        };

        return Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(printed)));
    }
}