using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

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

internal sealed record PrizeListFundRow(
    int Place, BowlerId BowlerId, string Name, string LegalName, string? UsbcId, int? QualifyingTotal,
    decimal Amount, bool IsScholarship);

internal sealed record PrizeListFund(string Name, IReadOnlyList<PrizeListFundRow> Winners);

internal sealed record PrizeListModel(
    string TournamentName, string? CenterName, DateOnly StartDate, DateOnly EndDate, int? Entries, int Finalists,
    IReadOnlyList<string> LanePatterns,
    IReadOnlyList<PrizeListPlaceRow> Places, IReadOnlyList<PrizeListSideRow> SidePrizes,
    // Hashed apart, so a tournament without fund winners hashes as it always has.
    [property: JsonIgnore] IReadOnlyList<PrizeListFund> Funds);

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
            SideRows(data, prizes, totals, oneBowler),
            Funds(data, totals));
    }

    // Sorted here, so the order rows come back from the database changes neither the print nor the hash.
    private static List<PrizeListFund> Funds(PrizeListData data, Dictionary<BowlerId, int> totals)
        => [.. data.Funds
            .Where(fund => fund.Winners.Count > 0)
            .OrderBy(fund => fund.Name, StringComparer.Ordinal)
            .Select(fund => new PrizeListFund(
                fund.Name,
                [.. fund.Winners
                    .Select(w => new PrizeListFundRow(
                        w.Place, w.BowlerId,
                        data.Bowlers[w.BowlerId].Name.ToDisplayName(),
                        data.Bowlers[w.BowlerId].Name.ToLegalName(),
                        data.Bowlers[w.BowlerId].UsbcId,
                        totals.TryGetValue(w.BowlerId, out var total) ? total : null,
                        w.Amount,
                        w.IsScholarship))
                    .OrderBy(w => w.Place)
                    .ThenBy(w => w.Name, StringComparer.Ordinal)
                    .ThenBy(w => w.BowlerId.ToString(), StringComparer.Ordinal)]))];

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

        var bytes = JsonSerializer.SerializeToUtf8Bytes(printed);

        if (model.Funds.Count > 0)
        {
            var funds = copy == PrizeListCopy.Usbc
                ? model.Funds
                : [.. model.Funds.Select(f => f with { Winners = [.. f.Winners.Select(w => w with { UsbcId = null })] })];
            bytes = [.. bytes, .. JsonSerializer.SerializeToUtf8Bytes(funds)];
        }

        return Convert.ToHexStringLower(SHA256.HashData(bytes));
    }
}