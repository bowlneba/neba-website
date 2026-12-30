namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>One bowler's place in a bracket. An empty slot is a line still to be filled.</summary>
/// <param name="Seed">Null when the bowler has none.</param>
/// <param name="Name">The display name; null for an empty slot or a roll-off.</param>
/// <param name="Score">As it prints, such as "235-40" or "Forfeit"; empty before it is bowled.</param>
/// <param name="Won">Whether they advanced, which prints bold on a heavy green line.</param>
/// <param name="RollOff">The last names of those rolling off for this place.</param>
internal sealed record BracketSlot(
    int? Seed = null,
    string? Name = null,
    string Score = "",
    bool Won = false,
    IReadOnlyList<string>? RollOff = null)
{
    public bool IsEmpty => Name is null && RollOff is null;
}

/// <summary>What prints inside a match.</summary>
internal sealed record BracketMatchNote(string? Lanes = null, string? Note = null);

/// <summary>A bracket to place.</summary>
/// <param name="FieldSize">From 2 to 64.</param>
/// <param name="Rounds">
/// The opening round holds a place for every seed of the next power of two, null where there is no such seed; each
/// later round holds half as many, and the last holds the champion alone. A seed with a bye is already in the second.
/// </param>
/// <param name="Notes">By round and match, both from 0, matches counted from the top of the left half.</param>
internal sealed record BracketModel(
    int FieldSize,
    IReadOnlyList<IReadOnlyList<BracketSlot?>> Rounds,
    IReadOnlyDictionary<(int Round, int Match), BracketMatchNote> Notes);

internal enum BracketTextAlign
{
    Left,
    Right,
    Center,
}

internal enum BracketTextKind
{
    Name,
    Score,
    Note,
    ChampionLabel,
    Champion,
}

internal enum BracketLineKind
{
    /// <summary>Nothing decided yet.</summary>
    Open,

    /// <summary>The way the winner went.</summary>
    Winner,

    /// <summary>The line of a bowler who went out.</summary>
    Loser,

    /// <summary>The upright of a match that is decided.</summary>
    Decided,
}

internal sealed record BracketLine(
    float X1, float Y1, float X2, float Y2, float Thickness, BracketLineKind Kind);

/// <summary>
/// Text to draw; Left is its left edge as measured, and Baseline where the letters sit. SeedLength counts the
/// characters at the start that are the seed, which prints smaller.
/// </summary>
internal sealed record BracketText(
    float Left,
    float Baseline,
    float Width,
    float Size,
    string Text,
    bool Bold,
    BracketTextAlign Align,
    BracketTextKind Kind,
    int SeedLength);

internal sealed record BracketPlacement(
    float NameSize, IReadOnlyList<BracketLine> Lines, IReadOnlyList<BracketText> Texts);

/// <summary>
/// Places a bracket of any size from 2 to 64 on one landscape page: half runs in from the left and half from the right,
/// the final sits in the middle and the champion below it. All positions are in points from the top left.
/// </summary>
internal static class BracketDrawing
{
    private const float LargestName = 9f;
    private const float SmallestName = 3.75f;
    private const float SmallestNote = 5.25f;
    private const float ChampionSize = 15f;
    private const float Thin = 0.75f;
    private const float Heavy = 2.25f;
    private const float FinalInset = 6f;

    /// <summary>The seed's size as a share of the name's.</summary>
    public const float SeedScale = 0.82f;
    private const float Inset = 2.25f;
    private const float Lift = 2.25f;

    private static readonly string[] Suffixes = ["Jr", "Jr.", "Sr", "Sr.", "II", "III", "IV"];

    public static BracketPlacement Place(BracketModel model, float width, float height)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentOutOfRangeException.ThrowIfLessThan(model.FieldSize, 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(model.FieldSize, 64);

        return new Page(model, width, height).Draw();
    }

    private readonly record struct SlotUnits(int Top, int Bottom, int Score);

    private sealed class Page
    {
        private readonly BracketModel _model;
        private readonly float _width;
        private readonly float _height;
        private readonly int _half;
        private readonly int _columns;
        private readonly float _step;
        private readonly List<BracketLine> _lines = [];
        private readonly List<BracketText> _texts = [];
        private readonly SlotUnits[][] _units;

        private float _size = LargestName;
        private float _noteSize;

        public Page(BracketModel model, float width, float height)
        {
            _model = model;
            _width = width;
            _height = height;
            _half = model.Rounds[0].Count / 2;
            _columns = model.Rounds.Count - 1;
            _step = height / _half;
            _units = [.. Enumerable.Range(0, _columns).Select(Measure)];
        }

        // Only the matches that are played: a bowler with a bye starts a column in.
        private bool IsPlayed(int place)
            => _columns == 1 || (_model.Rounds[0][place] is not null && _model.Rounds[0][place ^ 1] is not null);

        private static string Seed(BracketSlot slot)
            => slot.Seed is { } seed ? "#" + ReportText.Number(seed) + " " : string.Empty;

        private static string Name(BracketSlot slot)
            => slot.RollOff switch
            {
                null => slot.Name ?? string.Empty,
                { Count: > 2 } tied => ReportText.Count(tied.Count, "bowler"),
                { } tied => string.Join(" / ", tied),
            };

        // The seed is smaller than the name and never bold.
        private static int Units(string seed, string name)
            => (int)MathF.Ceiling(LatoMetrics.Units(seed, false) * SeedScale) + LatoMetrics.Units(name, true);

        // First names above last names, so a column needs only the wider of the two.
        private static (string Top, string Bottom) TwoLines(BracketSlot slot)
        {
            var name = Name(slot);

            if (slot.RollOff is not null)
            {
                var slash = name.IndexOf(" / ", StringComparison.Ordinal);

                return slash < 0 ? (string.Empty, name) : (name[..slash] + " /", name[(slash + 3)..]);
            }

            var cut = name.LastIndexOf(' ', StringComparison.Ordinal);

            if (cut > 0 && Suffixes.Contains(name[(cut + 1)..], StringComparer.Ordinal))
            {
                cut = name.LastIndexOf(' ', cut - 1, StringComparison.Ordinal);
            }

            return cut < 0 ? (string.Empty, name) : (name[..cut], name[(cut + 1)..]);
        }

        // What a column has to fit, in units, so fitting the type size does not measure the text again.
        private SlotUnits[] Measure(int round)
        {
            var oneLine = round == 0 && _columns > 1;

            return
            [
                .. _model.Rounds[round]
                    .Where((slot, place) => slot is { IsEmpty: false } && (!oneLine || IsPlayed(place)))
                    .Select(slot =>
                    {
                        var (top, bottom) = oneLine ? (string.Empty, Name(slot!)) : TwoLines(slot!);

                        // The seed leads the first line there is.
                        var seed = Seed(slot!);

                        // Room for a score is kept even before one is bowled.
                        return new SlotUnits(
                            top.Length > 0 ? Units(seed, top) : 0,
                            Units(top.Length > 0 ? string.Empty : seed, bottom),
                            Math.Max(LatoMetrics.Units("300", true), LatoMetrics.Units(slot!.Score, true)));
                    })
            ];
        }

        // How much of a column its lines leave unused: only the final's stop short.
        private float Shortfall(int round) => round > 0 && round == _columns - 1 ? FinalInset : 0;

        private float ColumnWidth(int round, float size)
        {
            var slots = _units[round];

            // The opening round puts a name on one line; later rounds use two.
            return round == 0 && _columns > 1
                ? slots
                    .Select(slot => LatoMetrics.Scale(slot.Bottom, size) + LatoMetrics.Scale(slot.Score, size) + 6)
                    .DefaultIfEmpty(size * 7)
                    .Max() + 4.5f
                : Math.Max(size * 7, slots
                    .Select(slot => Math.Max(
                        LatoMetrics.Scale(slot.Top, size) + 3,
                        LatoMetrics.Scale(slot.Bottom, size) + LatoMetrics.Scale(slot.Score, size) + 6))
                    .DefaultIfEmpty(0)
                    .Max()) + 4.5f + Shortfall(round);
        }

        // Every column is used twice but the middle one.
        private static float Needed(float[] widths) => (2 * widths.Sum()) - widths[^1];

        public BracketPlacement Draw()
        {
            float[] Widths() => [.. Enumerable.Range(0, _columns).Select(round => ColumnWidth(round, _size))];

            while ((Needed(Widths()) > _width || _size > _step * 0.72f) && _size > SmallestName)
            {
                _size -= 0.0375f;
            }

            _noteSize = Math.Max(SmallestNote, _size * 0.78f);

            var widths = Widths();
            var extra = Math.Min(34.5f, (_width - Needed(widths)) / ((2 * _columns) - 1));
            var padding = (_width - Needed(widths) - (extra * ((2 * _columns) - 1))) / 2;
            var columns = widths.Select(width => width + extra).ToArray();
            var centre = columns[^1];

            for (var side = 0; side < 2; side++)
            {
                DrawHalf(side == 1, columns, padding);

                // Each finalist's line stops short of the other half's upright, so it joins only its own.
                var inset = Shortfall(_columns - 1);
                Slot(
                    ((_width - centre) / 2) + (side == 1 ? inset : 0), FinalistY(side), centre - inset,
                    _model.Rounds[_columns - 1][side], twoLines: true,
                    decided: IsDecided(_columns - 1, 0));
            }

            DrawChampion(columns);
            Inside((_width - centre) / 2, centre, FinalistY(0), FinalistY(1), _columns - 1, 0, true);

            return new BracketPlacement(_size, _lines, _texts);
        }

        // The left half's winner takes the upper of the final's two lines.
        private float FinalistY(int side)
        {
            // A note of two lines needs the lines further apart, or it runs together and across the uprights.
            var second = _model.Notes.TryGetValue((_columns - 1, 0), out var note) && note is { Lanes: not null, Note: not null }
                ? _noteSize + 0.75f
                : 0;
            var offset = ((2 * _size) + _noteSize + 10.5f + second) / 2;

            return (_height / 2) + (side == 1 ? offset : -offset) + 6;
        }

        private bool IsDecided(int round, int place)
            => _model.Rounds[round][place]?.Won == true || _model.Rounds[round][place ^ 1]?.Won == true;

        private float Y(int round, int place)
            => (_step * (1 << round) * (place + 0.5f)) + Math.Min(_step * 0.35f, 3.75f);

        private void DrawHalf(bool right, float[] columns, float padding)
        {
            var edge = padding;

            // The last column is the final, drawn in the middle.
            for (var round = 0; round < _columns - 1; round++)
            {
                var width = columns[round];
                DrawColumn(round, right, right ? _width - edge - width : edge, width);
                edge += width;
            }
        }

        // One round's places in one half.
        private void DrawColumn(int round, bool right, float x, float width)
        {
            var count = _half >> round;
            var inner = right ? x : x + width;
            var first = right ? count : 0;

            for (var place = 0; place < count; place++)
            {
                if (round == 0 && !IsPlayed(first + place))
                {
                    continue;
                }

                var slot = _model.Rounds[round][first + place];
                var decided = IsDecided(round, first + place);
                Slot(x, Y(round, place), width, slot, twoLines: round > 0, decided);

                if (place % 2 == 0)
                {
                    Line(
                        inner, Y(round, place), inner, Y(round, place + 1),
                        decided ? BracketLineKind.Decided : BracketLineKind.Open);
                    Inside(x, width, Y(round, place), Y(round, place + 1), round, (first + place) / 2, round > 0);
                }

                // Green runs on to the line the winner moves to, over the upright drawn above.
                if (slot?.Won == true)
                {
                    var final = round == _columns - 2;
                    var side = right ? 1 : 0;
                    var next = final ? FinalistY(side) : Y(round + 1, place / 2);
                    var ahead = right ? _half >> (round + 1) : 0;
                    var onto = final
                        ? _model.Rounds[_columns - 1][side]
                        : _model.Rounds[round + 1][ahead + (place / 2)];
                    Leg(inner, Y(round, place), next, onto?.Won == true);
                }
            }
        }

        private void Slot(float x, float y, float width, BracketSlot? slot, bool twoLines, bool decided)
        {
            var beaten = decided ? BracketLineKind.Loser : BracketLineKind.Open;
            var kind = slot?.Won == true ? BracketLineKind.Winner : beaten;
            Line(x, y, x + width, y, kind);

            if (slot is not { IsEmpty: false })
            {
                return;
            }

            if (twoLines)
            {
                var (top, bottom) = TwoLines(slot);
                var seed = Seed(slot);
                Text(x + Inset, y - 3 - _size, _size, top, slot.Won, seed: top.Length > 0 ? seed : string.Empty);
                Text(x + Inset, y - Lift, _size, bottom, slot.Won, seed: top.Length > 0 ? string.Empty : seed);
            }
            else
            {
                Text(x + Inset, y - Lift, _size, Name(slot), slot.Won, seed: Seed(slot));
            }

            Text(x + width - 3, y - Lift, _size, slot.Score, slot.Won, BracketTextAlign.Right, BracketTextKind.Score);

            if (slot.RollOff is not null && !twoLines)
            {
                Text(x + Inset, y + _noteSize + 0.75f, _noteSize, "Roll-off", false, kind: BracketTextKind.Note);
            }
        }

        // A match is on a pair of lanes, so the pair sits inside the match: midway between the first bowler's line and
        // the second bowler's name.
        private void Inside(float x, float width, float y1, float y2, int round, int match, bool twoLines)
        {
            if (!_model.Notes.TryGetValue((round, match), out var note))
            {
                return;
            }

            List<string> lines = [.. new[] { note.Lanes, note.Note }.OfType<string>()];

            if (lines.Count == 0)
            {
                return;
            }

            var top = y2 - 3 - (_size * (twoLines ? 2 : 1));
            var lead = _noteSize + 0.75f;

            if (lines.Count * lead > top - y1)
            {
                lines = [string.Join(", ", lines)];
            }

            for (var i = 0; i < lines.Count; i++)
            {
                var baseline = ((y1 + top) / 2) + (_noteSize * 0.36f) + ((i - ((lines.Count - 1) / 2f)) * lead);
                Text(x + (width / 2), baseline, _noteSize, lines[i], false, BracketTextAlign.Center, BracketTextKind.Note);
            }
        }

        // Below the bracket, bottom middle, clear of every line.
        private void DrawChampion(float[] columns)
        {
            var champion = _model.Rounds[^1][0];
            var name = champion?.Name;
            var centre = _width / 2;
            var room = columns[^1] + (_columns > 1 ? 2 * columns[^2] : 0) - 18;
            var top = _height * 0.93f;
            var size = ChampionSize;

            var seed = champion is null ? string.Empty : Seed(champion);
            var wide = 0f;

            if (name is not null)
            {
                while ((wide = LatoMetrics.Scale(Units(seed, name), size)) > room && size > SmallestName)
                {
                    size -= 0.075f;
                }

                Text(centre, top - 5.25f, size, name, true, BracketTextAlign.Center, BracketTextKind.Champion, seed);
            }

            var rule = Math.Min(room, Math.Max(name is null ? 0 : wide + 30, 165));
            Text(centre, top - 25.5f, 9, "Champion", false, BracketTextAlign.Center, BracketTextKind.ChampionLabel);
            Line(
                centre - (rule / 2), top, centre + (rule / 2), top,
                name is null ? BracketLineKind.Open : BracketLineKind.Winner);
        }

        // A winner's line is heavier, easing off where a big field makes the type small.
        private float WinnerThickness => Math.Clamp(_size * 0.25f, 1.25f, Heavy);

        private void Line(float x1, float y1, float x2, float y2, BracketLineKind kind)
            => _lines.Add(new(x1, y1, x2, y2, kind == BracketLineKind.Winner ? WinnerThickness : Thin, kind));

        // A line's ends reach half its thickness further, so green ending on a thin line stops short to stay inside it.
        private void Leg(float x, float from, float to, bool ontoWinner)
        {
            var past = ontoWinner ? 0 : (WinnerThickness - Thin) / 2;
            Line(x, from, x, to - (MathF.Sign(to - from) * past), BracketLineKind.Winner);
        }

        private void Text(
            float x,
            float baseline,
            float size,
            string text,
            bool bold,
            BracketTextAlign align = BracketTextAlign.Left,
            BracketTextKind kind = BracketTextKind.Name,
            string seed = "")
        {
            if (text.Length == 0)
            {
                return;
            }

            var width = LatoMetrics.Width(seed, size * SeedScale, false) + LatoMetrics.Width(text, size, bold);
            var left = align switch
            {
                BracketTextAlign.Right => x - width,
                BracketTextAlign.Center => x - (width / 2),
                _ => x,
            };

            _texts.Add(new(left, baseline, width, size, seed + text, bold, align, kind, seed.Length));
        }
    }
}