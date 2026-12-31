using System.Collections.ObjectModel;
using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.Website.Server.Tournaments.Portal.PrizeList;

/// <summary>The prize list as it is being edited.</summary>
public sealed class PrizeListForm
{
    /// <summary>What the high qualifier is paid unless staff change it.</summary>
    public const decimal DefaultHighQualifierAmount = 75m;

    /// <summary>The high side cut prize unless staff change it.</summary>
    public const decimal DefaultHighSideCutTotal = 50m;

    private const decimal MaxAmount = 9999.99m;
    private const string AmountMessage = "Enter an amount above 0, up to $9,999.99, with at most 2 decimals.";
    private const string ShareMessage = "Each winner's share, rounded up to a whole dollar, cannot be more than $9,999.";

    private readonly Dictionary<string, PrizeBowlerResponse> _bowlers = [with(StringComparer.Ordinal)];
    private int _nextBallKey;

    private PrizeListForm(PrizeListResponse response)
    {
        Response = response;

        foreach (var bowler in response.Bowlers.Concat(response.UnusedEntryHolders))
        {
            _bowlers.TryAdd(bowler.BowlerId, bowler);
        }

        var source = response.SavedAtUtc is null ? response.Suggestions : response.SidePrizes;

        HighQualifierIds = new string?[response.TeamSize];
        HighQualifierAmount = Text(DefaultHighQualifierAmount);
        FillHighQualifiers(source);

        SideCutTotal = Text(response.HighSideCutTotal ?? DefaultHighSideCutTotal);
        FillSideCuts(source);
        FillBalls(source);
        FillTitleLines(source);
        FillUnusedLines(source);

        // The result's own mark: a sync starts a minor's ticked.
        Places = [.. response.PlacePrizes.Select(place => new PlaceRow(place))];
    }

    /// <summary>Starts from the saved prizes, or the suggestions when never saved.</summary>
    public static PrizeListForm From(PrizeListResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return new(response);
    }

    /// <summary>What the API answered, with any copies made since.</summary>
    public PrizeListResponse Response { get; private set; }

    /// <summary>Puts newly made copies in place of the ones read.</summary>
    public void SetCopies(SavedPrizeListCopyResponse publicCopy, SavedPrizeListCopyResponse usbcCopy)
        => Response = Response with { PublicCopy = publicCopy, UsbcCopy = usbcCopy };

    /// <summary>More than one bowler to an entry.</summary>
    public bool IsTeamEvent => Response.TeamSize > 1;
    /// <summary>Whether the high side cut section shows.</summary>
    public bool ShowsHighSideCut => Response.TeamSize == 1;
    /// <summary>Whether the balls section shows.</summary>
    public bool ShowsBalls => Response.TeamSize <= 2;
    /// <summary>Whether a raffle ball can be given.</summary>
    public bool ShowsRaffle => Response.TeamSize == 1;
    /// <summary>Whether the title entry section shows.</summary>
    public bool ShowsTitleEntry => TitleLines.Count > 0;
    /// <summary>Whether the unused entry section shows.</summary>
    public bool ShowsUnusedEntry => UnusedLines.Count > 0;

    /// <summary>The bowlers a prize can go to.</summary>
    public IReadOnlyCollection<PrizeBowlerResponse> Bowlers => Response.Bowlers;

    /// <summary>One picker for each bowler on an entry.</summary>
    public IList<string?> HighQualifierIds { get; }
    /// <summary>What each high qualifier is paid, as typed.</summary>
    public string HighQualifierAmount { get; set; }
    /// <summary>The high side cut prize before it is split, as typed.</summary>
    public string SideCutTotal { get; set; }
    /// <summary>Who can win the high side cut.</summary>
    public Collection<SideCutRow> SideCuts { get; } = [];
    /// <summary>The bowling balls given.</summary>
    public Collection<BallRow> Balls { get; } = [];
    /// <summary>One line for each first place winner of a title.</summary>
    public Collection<CashLine> TitleLines { get; } = [];
    /// <summary>One line for each holder of an unused entry.</summary>
    public Collection<CashLine> UnusedLines { get; } = [];
    /// <summary>The place prizes.</summary>
    public IReadOnlyList<PlaceRow> Places { get; }

    /// <summary>The bowler, or null when unknown.</summary>
    public PrizeBowlerResponse? Bowler(string? bowlerId)
        => bowlerId is null ? null : _bowlers.GetValueOrDefault(bowlerId);

    /// <summary>The bowler's display name.</summary>
    public string Name(string bowlerId) => Bowler(bowlerId)?.Name ?? "Unknown bowler";

    /// <summary>Whether their money can go to SMART.</summary>
    public bool MayTakeScholarship(string bowlerId) => Bowler(bowlerId)?.MayTakeScholarship ?? false;

    /// <summary>Adds a ball row.</summary>
    public BallRow AddBall(string reason, string? bowlerId = null)
    {
        var row = new BallRow { Key = _nextBallKey++, Reason = reason, BowlerId = bowlerId };
        Balls.Add(row);

        return row;
    }

    /// <summary>Ticks a winner, adding the row if needed.</summary>
    public void AddSideCutWinner(string bowlerId)
    {
        var row = SideCuts.FirstOrDefault(existing => existing.BowlerId == bowlerId);

        if (row is null)
        {
            row = SideCutRowFor(bowlerId);
            SideCuts.Add(row);
        }

        row.IsSelected = true;
    }

    // The same rounding as TournamentPrizeList.Share in the API.
    private static decimal TournamentShare(decimal total, int winners) => decimal.Ceiling(total / winners);

    /// <summary>The split to show: on a tie, or when rounding up changes a lone winner's share.</summary>
    public string? SplitText
    {
        get
        {
            var winners = SideCuts.Where(row => row.IsSelected).Select(row => Name(row.BowlerId)).ToList();

            if (winners.Count == 0 || !TryAmount(SideCutTotal, out var total))
            {
                return null;
            }

            var share = TournamentShare(total, winners.Count);

            return winners.Count switch
            {
                1 when share == total => null,
                1 => $"{winners[0]} receives {Money(share)}.",
                _ => $"Split {winners.Count.ToString(CultureInfo.InvariantCulture)} ways, each share rounded up to a whole dollar: "
                    + $"{winners.Humanize("and")} receive {Money(share)} each, {Money(share * winners.Count)} in all."
            };
        }
    }

    /// <summary>The high qualifier money inside a bowler's place money.</summary>
    public decimal HighQualifierCash(string bowlerId)
        => HighQualifierIds.Contains(bowlerId) && TryAmount(HighQualifierAmount, out var amount) ? amount : 0m;

    /// <summary>Title cash that is part of the place money. In team events it is extra money.</summary>
    public decimal? TitleCashInPlaceMoney(string bowlerId)
        => !IsTeamEvent
            && TitleLines.FirstOrDefault(line => line.BowlerId == bowlerId && line.IsCash) is { } line
            && TryAmount(line.Amount, out var amount)
                ? amount
                : null;

    /// <summary>Place money after the other lines come off.</summary>
    public decimal PlaceMoney(PlaceRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return Math.Max(
            row.Place.RecordedMoney
                - HighQualifierCash(row.Place.BowlerId)
                - (TitleCashInPlaceMoney(row.Place.BowlerId) ?? 0m),
            0m);
    }

    /// <summary>High qualifiers recorded with less than the prize.</summary>
    public IEnumerable<string> HighQualifierWarnings
    {
        get
        {
            if (!TryAmount(HighQualifierAmount, out var amount))
            {
                yield break;
            }

            foreach (var bowlerId in HighQualifierIds.OfType<string>())
            {
                var recorded = Places.FirstOrDefault(row => row.Place.BowlerId == bowlerId)?.Place.RecordedMoney ?? 0m;

                if (recorded < amount)
                {
                    yield return $"{Name(bowlerId)} is recorded with less than {Money(amount)}.";
                }
            }
        }
    }

    /// <summary>What stops a save, in page order.</summary>
    public IReadOnlyList<PrizeListProblem> Check()
    {
        List<PrizeListProblem> problems = [];

        CheckHighQualifiers(problems);
        CheckSideCuts(problems);
        CheckBalls(problems);
        CheckLines(problems, TitleLines, "pl-title-");
        CheckLines(problems, UnusedLines, "pl-unused-");

        return problems;
    }

    /// <summary>The request to save. Call only when <see cref="Check"/> finds nothing.</summary>
    public SavePrizeListRequest ToRequest(string tournamentId)
    {
        List<SidePrizeInput> prizes = [];

        prizes.AddRange(HighQualifierIds.OfType<string>().Select(id => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.HighQualifier,
            BowlerId = id,
            Amount = Amount(HighQualifierAmount)
        }));

        var winners = SideCuts.Where(row => row.IsSelected).ToList();

        // The API splits the total, so winners carry no amount.
        prizes.AddRange(winners.Select(row => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.HighSideCut,
            BowlerId = row.BowlerId,
            IsScholarship = MayTakeScholarship(row.BowlerId) && row.IsScholarship
        }));

        prizes.AddRange(Balls.Where(row => row.BowlerId is not null).Select(row => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.Ball,
            BallReason = ReasonValue(row.Reason),
            BowlerId = row.BowlerId!
        }));

        prizes.AddRange(TitleLines.Where(line => line.IsCash).Select(line => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.TitleEntryCash,
            BowlerId = line.BowlerId,
            Amount = Amount(line.Amount),
            // One-bowler cash follows the place prize's mark.
            IsScholarship = IsTeamEvent && MayTakeScholarship(line.BowlerId) && line.IsScholarship
        }));

        prizes.AddRange(UnusedLines.Where(line => line.IsCash).Select(line => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.UnusedEntry,
            BowlerId = line.BowlerId,
            Amount = Amount(line.Amount),
            IsScholarship = MayTakeScholarship(line.BowlerId) && line.IsScholarship
        }));

        return new SavePrizeListRequest
        {
            TournamentId = tournamentId,
            PrizeList = new PrizeListInput
            {
                SidePrizes = prizes,
                HighSideCutTotal = winners.Count > 0 ? Amount(SideCutTotal) : null,
                PlaceMarks = [.. Places
                    .Where(row => row.IsScholarship != row.Place.IsScholarship)
                    .Select(row => new PlaceScholarshipInput
                    {
                        BowlerId = row.Place.BowlerId,
                        IsScholarship = row.IsScholarship
                    })]
            }
        };
    }

    /// <summary>Money as the page shows it.</summary>
    public static string Money(decimal value) => "$" + value.ToString("#,##0.##", CultureInfo.InvariantCulture);

    private static string Text(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static bool TryAmount(string text, out decimal amount)
        => decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount)
            && amount > 0
            && amount <= MaxAmount
            && decimal.Round(amount, 2) == amount;

    private static decimal Amount(string text)
        => TryAmount(text, out var amount) ? amount : throw new InvalidOperationException("Check the form first.");

    private static int ReasonValue(string reason) => reason switch
    {
        BallPrizeReasonNames.FirstOut => BallPrizeReasonValues.FirstOut,
        BallPrizeReasonNames.Raffle => BallPrizeReasonValues.Raffle,
        _ => BallPrizeReasonValues.Other
    };

    private void FillHighQualifiers(IReadOnlyCollection<SidePrizeResponse> source)
    {
        var rows = source.Where(p => p.Kind == SidePrizeKindNames.HighQualifier).Take(Response.TeamSize).ToList();

        // Team events have no default: staff pick.
        if (IsTeamEvent && Response.SavedAtUtc is null)
        {
            return;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            HighQualifierIds[i] = rows[i].BowlerId;
        }

        if (rows.Count > 0 && rows[0].Amount is { } amount)
        {
            HighQualifierAmount = Text(amount);
        }
    }

    private void FillSideCuts(IReadOnlyCollection<SidePrizeResponse> source)
    {
        if (!ShowsHighSideCut)
        {
            return;
        }

        foreach (var candidate in Response.SideCutCandidates)
        {
            SideCuts.Add(new SideCutRow
            {
                BowlerId = candidate.BowlerId,
                SideCutName = candidate.SideCutName,
                Score = candidate.Total,
                IsScholarship = MayTakeScholarship(candidate.BowlerId)
            });
        }

        foreach (var prize in source.Where(p => p.Kind == SidePrizeKindNames.HighSideCut))
        {
            AddSideCutWinner(prize.BowlerId);
            SideCuts.First(row => row.BowlerId == prize.BowlerId).IsScholarship = prize.IsScholarship;
        }
    }

    private SideCutRow SideCutRowFor(string bowlerId) => new()
    {
        BowlerId = bowlerId,
        Score = Bowler(bowlerId)?.QualifyingTotal,
        IsScholarship = MayTakeScholarship(bowlerId)
    };

    private void FillBalls(IReadOnlyCollection<SidePrizeResponse> source)
    {
        if (!ShowsBalls)
        {
            return;
        }

        foreach (var prize in source.Where(p => p.Kind == SidePrizeKindNames.Ball))
        {
            AddBall(prize.BallReason!, prize.BowlerId);
        }

        if (Response.SavedAtUtc is not null)
        {
            return;
        }

        // A first out for each partner; one-bowler events add the raffle.
        while (Balls.Count(row => row.Reason == BallPrizeReasonNames.FirstOut) < Response.TeamSize)
        {
            AddBall(BallPrizeReasonNames.FirstOut);
        }

        if (ShowsRaffle)
        {
            AddBall(BallPrizeReasonNames.Raffle);
        }
    }

    private void FillTitleLines(IReadOnlyCollection<SidePrizeResponse> source)
    {
        var cash = source.Where(p => p.Kind == SidePrizeKindNames.TitleEntryCash)
            .ToDictionary(p => p.BowlerId, StringComparer.Ordinal);

        foreach (var winner in Response.TitleWinners)
        {
            var saved = cash.GetValueOrDefault(winner.BowlerId);
            cash.Remove(winner.BowlerId);
            TitleLines.Add(Line(winner.BowlerId, saved, Response.DefaultTitleEntryCash, winner));
        }

        // Saved for someone who is no longer first: shown so staff can take it off.
        foreach (var saved in cash.Values)
        {
            TitleLines.Add(Line(saved.BowlerId, saved, Response.DefaultTitleEntryCash, winner: null));
        }
    }

    private void FillUnusedLines(IReadOnlyCollection<SidePrizeResponse> source)
    {
        var cash = source.Where(p => p.Kind == SidePrizeKindNames.UnusedEntry)
            .ToDictionary(p => p.BowlerId, StringComparer.Ordinal);

        foreach (var holder in Response.UnusedEntryHolders)
        {
            var line = Line(holder.BowlerId, cash.GetValueOrDefault(holder.BowlerId), Response.UnusedEntryAmount, winner: null);
            line.IsStale = holder.IsRemoved;
            UnusedLines.Add(line);
        }
    }

    private CashLine Line(string bowlerId, SidePrizeResponse? saved, decimal? starting, TitleWinnerResponse? winner)
    {
        var amount = saved?.Amount ?? starting;

        return new CashLine
        {
            BowlerId = bowlerId,
            EarlierTitleName = winner?.EarlierTitleName,
            EarlierTitleEndDate = winner?.EarlierTitleEndDate,
            IsStale = winner is null,
            IsCash = saved is not null,
            Amount = amount is { } value ? Text(value) : string.Empty,
            IsScholarship = saved?.IsScholarship ?? MayTakeScholarship(bowlerId)
        };
    }

    private bool IsRemoved(string bowlerId) => Bowler(bowlerId)?.IsRemoved ?? false;

    private string RemovedMessage(string bowlerId)
        => $"{Name(bowlerId)} is no longer in this tournament's records. Take them off.";

    private void CheckHighQualifiers(List<PrizeListProblem> problems)
    {
        for (var i = 0; i < HighQualifierIds.Count; i++)
        {
            if (HighQualifierIds[i] is { } id && IsRemoved(id))
            {
                problems.Add(new("pl-hq-" + i.ToString(CultureInfo.InvariantCulture), RemovedMessage(id)));
            }
        }

        if (HighQualifierIds.Any(id => id is not null) && !TryAmount(HighQualifierAmount, out _))
        {
            problems.Add(new("pl-hq-amount", AmountMessage));
        }
    }

    private void CheckSideCuts(List<PrizeListProblem> problems)
    {
        if (!SideCuts.Any(row => row.IsSelected))
        {
            return;
        }

        if (TryAmount(SideCutTotal, out var total)
            && TournamentShare(total, SideCuts.Count(row => row.IsSelected)) > MaxAmount)
        {
            problems.Add(new("pl-cut-total", ShareMessage));
        }

        if (!TryAmount(SideCutTotal, out _))
        {
            problems.Add(new("pl-cut-total", AmountMessage));
        }

        problems.AddRange(SideCuts
            .Where(row => row.IsSelected && IsRemoved(row.BowlerId))
            .Select(row => new PrizeListProblem("pl-cut-" + row.BowlerId, RemovedMessage(row.BowlerId))));
    }

    private void CheckBalls(List<PrizeListProblem> problems)
    {
        HashSet<(string, string)> seen = [];

        foreach (var row in Balls)
        {
            var field = "pl-ball-" + row.Key.ToString(CultureInfo.InvariantCulture);

            if (row.BowlerId is null)
            {
                problems.Add(new(field, "Choose the bowler for this ball, or remove it."));
            }
            else if (IsRemoved(row.BowlerId))
            {
                problems.Add(new(field, RemovedMessage(row.BowlerId)));
            }
            else if (!seen.Add((row.BowlerId, row.Reason)))
            {
                problems.Add(new(field, $"{Name(row.BowlerId)} already has a ball for this reason."));
            }
        }
    }

    private void CheckLines(List<PrizeListProblem> problems, IEnumerable<CashLine> lines, string prefix)
    {
        foreach (var line in lines.Where(line => line.IsCash))
        {
            if (line.IsStale)
            {
                problems.Add(new(prefix + line.BowlerId, RemovedMessage(line.BowlerId)));
            }
            else if (!TryAmount(line.Amount, out _))
            {
                problems.Add(new(prefix + line.BowlerId, AmountMessage));
            }
        }
    }
}

/// <summary>Something that stops a save, and the field it belongs to.</summary>
public sealed record PrizeListProblem(string FieldId, string Message);

/// <summary>Someone who can win the high side cut.</summary>
public sealed class SideCutRow
{
    /// <summary>The bowler.</summary>
    public required string BowlerId { get; init; }

    /// <summary>Null for someone staff added from outside the list.</summary>
    public string? SideCutName { get; init; }

    /// <summary>Qualifying total.</summary>
    public int? Score { get; init; }
    /// <summary>Whether they win it.</summary>
    public bool IsSelected { get; set; }
    /// <summary>Whether the money goes to SMART.</summary>
    public bool IsScholarship { get; set; }
}

/// <summary>A bowling ball given.</summary>
public sealed class BallRow
{
    /// <summary>Identifies the row while editing.</summary>
    public required int Key { get; init; }
    /// <summary>Why it was given.</summary>
    public required string Reason { get; set; }
    /// <summary>Who got it; null until chosen.</summary>
    public string? BowlerId { get; set; }
}

/// <summary>A bowler who may be paid cash for an entry.</summary>
public sealed class CashLine
{
    /// <summary>The bowler.</summary>
    public required string BowlerId { get; init; }
    /// <summary>The earlier title that holds their entry.</summary>
    public string? EarlierTitleName { get; init; }
    /// <summary>When that tournament ended.</summary>
    public DateOnly? EarlierTitleEndDate { get; init; }
    /// <summary>Saved for someone the records no longer support.</summary>
    public bool IsStale { get; set; }
    /// <summary>Whether they are paid cash.</summary>
    public bool IsCash { get; set; }
    /// <summary>The cash, as typed.</summary>
    public required string Amount { get; set; }
    /// <summary>Whether the money goes to SMART.</summary>
    public bool IsScholarship { get; set; }
}

/// <summary>A place prize and its SMART tick.</summary>
/// <param name="place">The prize as the API has it.</param>
public sealed class PlaceRow(PlacePrizeResponse place)
{
    /// <summary>The prize as the API has it.</summary>
    public PlacePrizeResponse Place { get; } = place;
    /// <summary>Whether the money goes to SMART.</summary>
    public bool IsScholarship { get; set; } = place.IsScholarship;
}