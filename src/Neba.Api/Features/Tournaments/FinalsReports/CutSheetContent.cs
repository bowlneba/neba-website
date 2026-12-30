using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments.FinalsReports;

internal sealed record CutSheetRow(string Name, string Total, string? Note);

/// <summary>One boxed list on the cut sheet.</summary>
/// <param name="Title">The box's name.</param>
/// <param name="CutScore">The lowest score that got in; null when the heading shows none.</param>
/// <param name="Facts">The lines under the heading.</param>
/// <param name="Rows">The bowlers.</param>
/// <param name="Body">Words in place of rows.</param>
/// <param name="HeadingColor">A side cut's color as <c>#RRGGBB</c>; null for the usual heading.</param>
internal sealed record CutSheetBox(
    string Title,
    string? CutScore,
    IReadOnlyList<string> Facts,
    IReadOnlyList<CutSheetRow> Rows,
    string? Body = null,
    string? HeadingColor = null);

internal sealed record CutSheetTotal(string Value, string Label, string? Note = null);

/// <summary>Every word on a cut sheet, apart from its heading.</summary>
/// <param name="Totals">The line of counts across the top.</param>
/// <param name="Squads">One box for each squad.</param>
/// <param name="SideCuts">One box for each side cut with an entry.</param>
/// <param name="AtLarge">Null when there is no at large cut and no replacement.</param>
/// <param name="Others">Roll-offs, cash spots and the first five out.</param>
/// <param name="Key">What the marks mean.</param>
internal sealed record CutSheetContent(
    IReadOnlyList<CutSheetTotal> Totals,
    IReadOnlyList<CutSheetBox> Squads,
    IReadOnlyList<CutSheetBox> SideCuts,
    CutSheetBox? AtLarge,
    IReadOnlyList<CutSheetBox> Others,
    string Key)
{
    private const string AtLargeTitle = "At large";
    private const string ReEntry = "Re-entry";
    private const string Replacement = "Replacement";

    public static CutSheetContent From(FinalsCutReading reading, FinalsCutOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(reading);
        ArgumentNullException.ThrowIfNull(outcome);

        return new Writer(reading, outcome).Write();
    }

    private sealed class Writer(FinalsCutReading reading, FinalsCutOutcome outcome)
    {
        private readonly FinalsCut _cut = reading.Cut;

        public CutSheetContent Write()
        {
            var squads = _cut.Squads.Select(Squad).ToList();
            var sideCuts = _cut.Pools.Select((pool, index) => (pool, index))
                .Where(x => x.pool.Entries > 0)
                .Select(x => SideCut(x.pool, x.index))
                .ToList();
            var atLarge = AtLarge();
            List<CutSheetBox> others = [.. _cut.RollOffs.Select(RollOff)];

            var cashers = _cut.Cashers.Where(c => !outcome.Replacements.Contains(c.CompetitorId)).ToList();
            if (cashers.Count > 0)
            {
                others.Add(new("Cash spots", null, [ReportText.Count(cashers.Count, "spot")],
                    [.. cashers.Select(c => Row(c.CompetitorId, c.Total, Marks(c.CompetitorId)))]));
            }

            if (_cut.IsProjected && _cut.FirstFiveOut.Count > 0)
            {
                others.Add(new("First five out", null, ["The next best scores so far"],
                    [.. _cut.FirstFiveOut.Select(b => Row(b.CompetitorId, b.Total, Waiting(b.CompetitorId)))]));
            }

            var rows = squads.Concat(sideCuts).Concat(others).Concat(atLarge is null ? [] : [atLarge])
                .SelectMany(box => box.Rows)
                .ToList();

            return new(Totals(), squads, sideCuts, atLarge, others, Key(sideCuts, rows));
        }

        private List<CutSheetTotal> Totals()
        {
            var held = _cut.Squads.Where(s => !s.IsScored).ToList();
            var note = held.Count == 0
                ? null
                : ReportText.Number(held.Sum(s => s.Spots)) + " held for "
                    + string.Join(" and ", held.Select(s => ReportText.ShortSquadName(reading.SquadStarts[s.SquadId])));

            return
            [
                new(ReportText.Number(_cut.Entries), "Entries"),
                new(ReportText.Number(_cut.Bowlers), "Bowlers"),
                new(ReportText.Number(_cut.FinalistCount), "Finalists", note),
                .. _cut.Pools.Select((pool, index) => (pool, index))
                    .Where(x => x.pool.Entries > 0)
                    .Select(x => new CutSheetTotal(
                        ReportText.Number(x.pool.Entries), reading.PoolNames[x.index] + " entries")),
            ];
        }

        private CutSheetBox Squad(FinalsCutSquadResult squad)
        {
            var name = ReportText.SquadName(reading.SquadStarts[squad.SquadId]);

            if (!squad.IsScored)
            {
                return new(name, null,
                    [
                        ReportText.Count(squad.Entries, "paid entry", "paid entries") + ", "
                            + ReportText.Count(squad.Spots, "spot") + " held"
                    ],
                    [], "Still to bowl");
            }

            List<string> facts =
                [ReportText.Count(squad.Entries, "entry", "entries") + ", " + ReportText.Count(squad.Spots, "spot")];

            if (squad.Qualifiers.Count > squad.Spots)
            {
                facts.Add(ReportText.Number(squad.Qualifiers.Count) + " advance because of a tie");
            }

            var rows = squad.Qualifiers.Select(qualifier =>
            {
                string? earlier = qualifier.AdvancedInSquadId is { } id
                    ? "Advanced " + ReportText.ShortSquadName(reading.SquadStarts[id])
                        + ", seeded on " + ReportText.Number(_cut.BestTotals[qualifier.CompetitorId])
                    : null;

                return Row(qualifier.CompetitorId, qualifier.Total, Join(earlier, Mark(qualifier.CompetitorId)));
            });

            return new(name, Score(squad.CutScore), facts, [.. rows]);
        }

        private CutSheetBox SideCut(FinalsCutPool pool, int index)
        {
            var entries = ReportText.Count(pool.Entries, "entry", "entries");
            var name = reading.PoolNames[index];

            if (pool.Spots == 0)
            {
                List<string> none = [entries + ", no spot"];
                if (pool.CountedIn.Count > 0)
                {
                    none.Add("Counted in " + string.Join(" and ", pool.CountedIn.Select(i => reading.PoolNames[i])));
                }

                return new(name, null, none, [], HeadingColor: reading.PoolColors[index]);
            }

            List<string> facts = [entries + ", " + ReportText.Count(pool.Spots, "spot")];
            facts.AddRange(pool.TakenIn.Select(taken =>
                "Includes " + ReportText.Number(taken.Count) + " from " + reading.PoolNames[taken.FromPool]));

            return new(name, Score(pool.CutScore), facts,
            [
                .. pool.Bowlers.Select(bowler => Row(bowler.CompetitorId, bowler.Total, Join(
                    bowler.Mark switch
                    {
                        FinalsPoolMark.Squad => "Squad",
                        FinalsPoolMark.AtLarge => AtLargeTitle,
                        _ => null,
                    },
                    Mark(bowler.CompetitorId))))
            ], HeadingColor: reading.PoolColors[index]);
        }

        private CutSheetBox? AtLarge()
        {
            var replacements = outcome.Replacements
                .Select(id => Row(
                    id, _cut.BestTotals.TryGetValue(id, out var total) ? total : null,
                    Join(Replacement, ReEntryMark(id))))
                .ToList();

            if (_cut.AtLarge is not { } atLarge)
            {
                return replacements.Count == 0 ? null : new(AtLargeTitle, null, [], replacements);
            }

            var rolled = _cut.RollOffs.Where(r => r.Kind == FinalsRollOffKind.AtLarge).Sum(r => r.Spots);
            var spots = ReportText.Count(atLarge.Spots, "spot");

            return new(AtLargeTitle, Score(atLarge.CutScore),
                [rolled == 0 ? spots : spots + ", " + ReportText.Number(rolled) + " by roll-off"],
                [
                    .. atLarge.Bowlers.Select(b => Row(
                        b.CompetitorId, b.Total, Join(Waiting(b.CompetitorId), Mark(b.CompetitorId)))),
                    .. replacements,
                ]);
        }

        private CutSheetBox RollOff(FinalsRollOff rollOff)
        {
            var bowlers = ReportText.Count(rollOff.Bowlers.Count, "bowler");
            var spots = ReportText.Count(rollOff.Spots, "spot");

            var what = rollOff.Kind switch
            {
                FinalsRollOffKind.SideCut =>
                    bowlers + " for " + ReportText.Count(rollOff.Spots, reading.PoolNames[rollOff.Pool!.Value] + " spot"),
                FinalsRollOffKind.LastSeed => bowlers + " for " + spots + " in the bracket",
                _ => bowlers + " for " + spots + " at large",
            };

            what += string.Concat(rollOff.Minimums.Select(minimum =>
                ", at least " + ReportText.Number(minimum.Count) + " from " + reading.PoolNames[minimum.Pool]));

            List<string> facts = [what];

            var losers = rollOff.Bowlers.Count - rollOff.Spots;
            if (rollOff.OthersCashing > 0)
            {
                facts.Add(rollOff.OthersCashing >= losers
                    ? "The others cash"
                    : ReportText.Number(rollOff.OthersCashing) + " of the others cash");
            }

            return new("Roll-off", null, facts,
            [
                .. rollOff.Bowlers.Select(id => Row(
                    id, _cut.BestTotals.TryGetValue(id, out var total) ? total : null,
                    Join(Waiting(id), Mark(id))))
            ]);
        }

        private string Key(List<CutSheetBox> sideCuts, List<CutSheetRow> rows)
        {
            bool Marked(string mark)
                => rows.Exists(row => row.Note?.Split(", ").Contains(mark, StringComparer.Ordinal) == true);

            bool SideMarked(string mark) => sideCuts
                .SelectMany(box => box.Rows)
                .Any(row => row.Note?.Split(", ").Contains(mark, StringComparer.Ordinal) == true);

            string?[] sentences =
            [
                "The score in a heading is the lowest that got in.",
                SideMarked("Squad") ? "Squad: also made a squad cut." : null,
                SideMarked(AtLargeTitle) ? AtLargeSentence() : null,
                Marked(ReEntry) ? "Re-entry: bowled more than one squad." : null,
                Marked("Advanced") ? "Advanced: won the roll-off." : null,
                Marked("In finals") ? "In finals: won the roll-off or took an open spot." : null,
                Marked(Replacement)
                    ? "Replacement: took the spot of someone who did not bowl the finals, and does not change the heading score."
                    : null,
            ];

            return string.Join(" ", sentences.Where(sentence => sentence is not null));
        }

        private string AtLargeSentence()
            => reading.StartDate.Year == 2026
                ? "At large: would have made at large without the side cut."
                : "At large: also made at large.";

        // A bowler entered in a squad still to bowl, then a re-entry.
        private string? Waiting(Ulid bowler)
        {
            var entered = _cut.IsProjected && _cut.UnbowledEntries.TryGetValue(bowler, out var squads)
                ? "Entered " + string.Join(
                    " and ", squads.Select(id => ReportText.ShortSquadName(reading.SquadStarts[id])))
                : null;

            return Join(entered, ReEntryMark(bowler));
        }

        // Only while a squad is still to bowl: once every squad is scored it changes nothing.
        private string? ReEntryMark(Ulid bowler)
            => _cut.IsProjected && _cut.ReEntries.Contains(bowler) ? ReEntry : null;

        private string? Marks(Ulid bowler) => Join(ReEntryMark(bowler), Mark(bowler));

        private string? Mark(Ulid bowler)
            => outcome.Marks.TryGetValue(bowler, out var mark)
                ? mark switch
                {
                    FinalsCutMark.Advanced => "Advanced",
                    FinalsCutMark.InFinals => "In finals",
                    _ => "Did not bowl finals",
                }
                : null;

        private CutSheetRow Row(Ulid bowler, int? total, string? note)
            => new(
                reading.Names[bowler].ToDisplayName(),
                total is { } score ? ReportText.Number(score) : string.Empty,
                note);

        private static string? Score(int? score) => score is { } value ? ReportText.Number(value) : null;

        private static string? Join(params string?[] notes)
        {
            var kept = string.Join(", ", notes.Where(note => note is not null));

            return kept.Length == 0 ? null : kept;
        }
    }
}