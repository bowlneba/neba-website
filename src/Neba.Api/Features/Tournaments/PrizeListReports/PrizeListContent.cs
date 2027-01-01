using System.Globalization;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Reports;

namespace Neba.Api.Features.Tournaments.PrizeListReports;

/// <summary>One printed line.</summary>
/// <param name="Label">The place, or what a side prize is for; an empty place continues a tie.</param>
/// <param name="Name">The bowler.</param>
/// <param name="UsbcId">Set on the USBC copy only.</param>
/// <param name="Score">Qualifying total on the public copy, total pins on the USBC copy.</param>
/// <param name="Games">USBC places only.</param>
/// <param name="Points">Public places only.</param>
/// <param name="Prize">What they get, with any SMART mark.</param>
/// <param name="Smart">Whether any of it went to SMART.</param>
/// <param name="StartsGroup">Whether a rule goes above the line.</param>
internal sealed record PrizeListLine(
    string Label, string Name, string? UsbcId, string Score, string Games, string Points, string Prize, bool Smart,
    bool StartsGroup);

/// <summary>One side prize fund's winners.</summary>
internal sealed record PrizeListFundContent(string Heading, IReadOnlyList<PrizeListLine> Lines);

/// <summary>A prize list copy as the words it prints.</summary>
internal sealed record PrizeListContent(
    IReadOnlyList<string> Facts, IReadOnlyList<PrizeListLine> Places, IReadOnlyList<PrizeListLine> SidePrizes,
    IReadOnlyList<PrizeListFundContent> Funds, bool ShowsUsbcIds)
{
    public static PrizeListContent From(PrizeListModel model, PrizeListCopy copy)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(copy);

        var usbc = copy == PrizeListCopy.Usbc;

        // USBC prints one amount for each bowler, so a team winner's title entry cash joins their place line.
        var teamCash = usbc
            ? model.SidePrizes.Where(IsTitleCash)
                .Where(side => model.Places.Any(place => place.BowlerId == side.BowlerId))
                .ToDictionary(side => side.BowlerId)
            : [];

        var sides = model.SidePrizes
            .Where(side => !usbc || (side.BallReason is null && !(IsTitleCash(side) && teamCash.ContainsKey(side.BowlerId))));

        return new(
            FactsOf(model),
            PlaceLines(model, usbc, teamCash),
            SideLines(sides, usbc),
            [.. model.Funds.Select(fund => new PrizeListFundContent(fund.Name, FundLines(fund, usbc)))],
            usbc);
    }

    private static bool IsTitleCash(PrizeListSideRow side) => side.Kind == SidePrizeKind.TitleEntryCash.Name;

    private static List<string> FactsOf(PrizeListModel model)
    {
        List<string> facts = [];

        if (model.Entries is { } entries)
        {
            facts.Add($"Entries: {Number(entries)}");
        }

        if (model.Finalists > 0)
        {
            facts.Add($"Finalists: {Number(model.Finalists)}");
        }

        if (model.LanePatterns.Count > 0)
        {
            facts.Add($"Lane pattern: {string.Join("; ", model.LanePatterns)}");
        }

        return facts;
    }

    private static List<PrizeListLine> PlaceLines(
        PrizeListModel model, bool usbc,
        IReadOnlyDictionary<Bowlers.Domain.BowlerId, PrizeListSideRow> teamCash)
    {
        List<PrizeListLine> lines = [];
        int? printed = null;

        foreach (var row in model.Places)
        {
            var side = teamCash.GetValueOrDefault(row.BowlerId);
            var money = usbc ? row.PlaceMoney + (row.TitleEntryCash ?? 0m) + (side?.Amount ?? 0m) : row.PlaceMoney;
            var smart = money > 0 && (row.IsScholarship || (side?.IsScholarship ?? false));

            if (money <= 0 && row.TitleEntryCash is null && !row.ChampionsEntry)
            {
                continue;
            }

            var first = printed != row.Place;
            printed = row.Place;

            lines.Add(PlaceLine(row, usbc, first, PrizeOf(row, usbc, money, smart), smart));
        }

        return lines;
    }

    private static string PrizeOf(PrizeListPlaceRow row, bool usbc, decimal money, bool smart)
    {
        List<string> prize = [];

        if (money > 0)
        {
            prize.Add(Marked(Money(money), smart));
        }

        // A used entry prints nothing for USBC.
        if (!usbc && row.TitleEntryCash is { } cash)
        {
            prize.Add($"ToC Entry Paid out {Money(cash)}");
        }
        else if (!usbc && row.ChampionsEntry)
        {
            prize.Add("+ ToC Entry");
        }

        return string.Join('\n', prize);
    }

    private static PrizeListLine PlaceLine(PrizeListPlaceRow row, bool usbc, bool first, string prize, bool smart)
        => new(
            first ? Number(row.Place) : string.Empty,
            usbc ? row.LegalName : row.Name,
            usbc ? row.UsbcId : null,
            usbc ? Number(row.Played?.Pins) : Number(row.QualifyingTotal),
            usbc ? Number(row.Played?.Games) : string.Empty,
            usbc ? string.Empty : Number(row.Points),
            prize,
            smart,
            first);

    private static List<PrizeListLine> SideLines(IEnumerable<PrizeListSideRow> sides, bool usbc)
    {
        List<PrizeListLine> lines = [];
        string? kind = null;

        foreach (var side in sides)
        {
            // Ties for high side cut share a group; each ball is its own.
            var group = side.Kind + side.BallReason;
            var smart = side.IsScholarship && side.Amount > 0;

            lines.Add(new(
                LabelOf(side),
                usbc ? side.LegalName : side.Name,
                usbc ? side.UsbcId : null,
                Number(side.QualifyingTotal),
                string.Empty,
                string.Empty,
                side.Amount is { } amount ? Marked(Money(amount), smart) : "Bowling ball certificate",
                smart,
                kind != group));

            kind = group;
        }

        return lines;
    }

    private static List<PrizeListLine> FundLines(PrizeListFund fund, bool usbc)
    {
        List<PrizeListLine> lines = [];
        int? printed = null;

        foreach (var row in fund.Winners)
        {
            var first = printed != row.Place;
            printed = row.Place;

            lines.Add(new(
                first ? Number(row.Place) : string.Empty,
                usbc ? row.LegalName : row.Name,
                usbc ? row.UsbcId : null,
                Number(row.QualifyingTotal),
                string.Empty,
                string.Empty,
                Marked(Money(row.Amount), row.IsScholarship),
                row.IsScholarship,
                first));
        }

        return lines;
    }

    private static string LabelOf(PrizeListSideRow side)
    {
        if (side.BallReason is { } reason)
        {
            return BallLabel(BallPrizeReason.FromName(reason));
        }

        var kind = SidePrizeKind.FromName(side.Kind);

        return kind switch
        {
            _ when kind == SidePrizeKind.HighQualifier => "High qualifier",
            _ when kind == SidePrizeKind.HighSideCut && side.SideCutName is null => "High side cut",
            _ when kind == SidePrizeKind.HighSideCut => $"High side cut ({side.SideCutName})",
            _ when kind == SidePrizeKind.UnusedEntry => "Unused Tournament of Champions entry",
            _ => "ToC Entry Paid out"
        };
    }

    private static string BallLabel(BallPrizeReason reason) => reason switch
    {
        _ when reason == BallPrizeReason.FirstOut => "First out of the money",
        _ when reason == BallPrizeReason.Raffle => "Raffle",
        _ => "Other"
    };

    private static string Marked(string money, bool smart) => smart ? money + " SMART" : money;

    private static string Money(decimal amount) => amount.ToString("$#,##0.##", ReportDocument.Culture);

    private static string Number(int? value) => value?.ToString("N0", ReportDocument.Culture) ?? string.Empty;
}