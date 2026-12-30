using System.Globalization;

using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.FinalsReports;

[UnitTest]
[Component("Tournaments")]
public sealed class BracketDrawingTests
{
    private const float Width = 748;
    private const float Height = 496;

    private static readonly string[] TiedNames = ["Blackwater", "Pinecroft", "Oakhurst"];

    public static TheoryData<int> EveryFieldSize => [.. Enumerable.Range(2, 63)];

    private static (float Left, float Top, float Right, float Bottom) Bounds(BracketText text)
        => (text.Left, text.Baseline - (text.Size * 0.74f), text.Left + text.Width, text.Baseline + (text.Size * 0.2f));

    private static bool Overlap(BracketText a, BracketText b)
    {
        var (first, second) = (Bounds(a), Bounds(b));

        return first.Left < second.Right - 0.1f && second.Left < first.Right - 0.1f
            && first.Top < second.Bottom - 0.1f && second.Top < first.Bottom - 0.1f;
    }

    [Theory(DisplayName = "Nothing should overlap or leave the page, at every field size")]
    [MemberData(nameof(EveryFieldSize))]
    public void Place_ShouldKeepEverythingApart(int fieldSize)
    {
        foreach (var played in new[] { true, false })
        {
            // Arrange
            var model = BracketModelFactory.Create(fieldSize, played);

            // Act
            var placement = BracketDrawing.Place(model, Width, Height);

            // Assert
            var overlaps = placement.Texts
                .SelectMany((a, i) => placement.Texts.Skip(i + 1).Where(b => Overlap(a, b)).Select(b => a.Text + " / " + b.Text))
                .ToList();
            overlaps.ShouldBeEmpty();
            placement.Texts.Select(Bounds).ShouldAllBe(
                box => box.Left >= -0.1f && box.Right <= Width + 0.1f && box.Top >= -0.1f && box.Bottom <= Height + 0.1f);
            placement.Lines.ShouldAllBe(
                line => line.X1 >= -0.1f && line.X2 <= Width + 0.1f && line.Y1 >= 0 && line.Y2 <= Height);
        }
    }

    [Theory(DisplayName = "There should be a match for every bowler but the champion")]
    [MemberData(nameof(EveryFieldSize))]
    public void Place_ShouldDrawFieldLessOneMatches(int fieldSize)
    {
        // Arrange
        var model = BracketModelFactory.Create(fieldSize);

        // Act
        var placement = BracketDrawing.Place(model, Width, Height);

        // Assert: every match but the final has an upright, and every match has its lanes.
        model.Notes.Count.ShouldBe(fieldSize - 1);
        placement.Lines
            .Count(line => Math.Abs(line.X1 - line.X2) < 0.01f && line.Kind != BracketLineKind.Winner)
            .ShouldBe(Math.Max(fieldSize - 2, 0));
        placement.Texts.Count(text => text.Text.Contains("Lanes", StringComparison.Ordinal)).ShouldBe(fieldSize - 1);
    }

    [Theory(DisplayName = "The top seeds should get the byes")]
    [InlineData(35, 29)]
    [InlineData(11, 5)]
    [InlineData(64, 0)]
    public void Place_ShouldStartByesAColumnIn(int fieldSize, int byes)
    {
        // Arrange: nothing bowled, so only the seeded names print.
        var model = BracketModelFactory.Create(fieldSize, played: false, lanes: false);

        // Act
        var placement = BracketDrawing.Place(model, Width, Height);

        // Assert: a bye prints its name on two lines, seed and first name above, an opening match on one.
        var seeded = placement.Texts
            .Where(text => text.Kind == BracketTextKind.Name && text.SeedLength > 0)
            .Select(text => text.Text.Split(' '))
            .ToList();
        seeded.Count.ShouldBe(fieldSize);
        seeded.Where(words => words.Length == 2)
            .Select(words => int.Parse(words[0][1..], CultureInfo.InvariantCulture))
            .Order()
            .ShouldBe(Enumerable.Range(1, byes));
    }

    [Theory(DisplayName = "The champion should be clear of every bracket line")]
    [MemberData(nameof(EveryFieldSize))]
    public void Place_ShouldKeepChampionClear(int fieldSize)
    {
        // Arrange
        var model = BracketModelFactory.Create(fieldSize);

        // Act
        var placement = BracketDrawing.Place(model, Width, Height);

        // Assert
        var champion = placement.Texts.Single(text => text.Kind == BracketTextKind.Champion);
        var (left, top, right, bottom) = Bounds(champion);
        var rule = placement.Lines[^1];
        placement.Lines.ShouldNotContain(line =>
            line != rule
            && Math.Min(line.X1, line.X2) < right && Math.Max(line.X1, line.X2) > left
            && Math.Min(line.Y1, line.Y2) < bottom && Math.Max(line.Y1, line.Y2) > top);
    }

    [Fact(DisplayName = "Each winner's green should run to the line they move to")]
    public void Place_ShouldRunGreenToTheNextLine()
    {
        // Arrange
        var model = BracketModelFactory.Create(8);

        // Act
        var placement = BracketDrawing.Place(model, Width, Height);

        // Assert: every upright leg ends on a line one column in, green or red by how that match went.
        var across = placement.Lines.Where(line => Math.Abs(line.Y1 - line.Y2) < 0.01f).ToList();
        var legs = placement.Lines
            .Where(line => line.Kind == BracketLineKind.Winner && Math.Abs(line.X1 - line.X2) < 0.01f)
            .ToList();
        legs.Count.ShouldBe(6);
        // Its far edge sits flush with that line's, so no green shows beyond a thin one.
        legs.ShouldAllBe(leg => across.Any(line =>
            Math.Abs(Math.Abs(line.Y1 - leg.Y2) - ((leg.Thickness - line.Thickness) / 2)) < 0.01f
            && (Math.Abs(line.X1 - leg.X1) < 0.01f || Math.Abs(line.X2 - leg.X1) < 0.01f)));
    }

    [Theory(DisplayName = "Each final line should join only its own half")]
    [InlineData(false)]
    [InlineData(true)]
    public void Place_ShouldKeepFinalLinesToTheirOwnHalf(bool rightWins)
    {
        // Arrange: the factory's champion comes from the left, so swap the winner for the right.
        var model = BracketModelFactory.Create(8);
        var finalists = model.Rounds[^2].Select((slot, side) => slot! with { Won = side == 1 == rightWins }).ToArray();
        model = model with { Rounds = [.. model.Rounds.Take(model.Rounds.Count - 2), finalists, model.Rounds[^1]] };

        // Act
        var placement = BracketDrawing.Place(model, Width, Height);

        // Assert: the final's two lines cross the middle of the page, above the champion's.
        var lines = placement.Lines
            .SkipLast(1)
            .Where(line => Math.Abs(line.Y1 - line.Y2) < 0.01f && line.X1 < Width / 2 && line.X2 > Width / 2)
            .OrderBy(line => line.Y1)
            .ToList();
        var uprights = placement.Lines.Where(line => Math.Abs(line.X1 - line.X2) < 0.01f).ToList();
        lines.Count.ShouldBe(2);
        uprights.ShouldNotContain(upright => Math.Abs(upright.X1 - lines[0].X2) < 0.01f);
        uprights.ShouldNotContain(upright => Math.Abs(upright.X1 - lines[1].X1) < 0.01f);
        uprights.ShouldContain(upright => Math.Abs(upright.X1 - lines[0].X1) < 0.01f);
        uprights.ShouldContain(upright => Math.Abs(upright.X1 - lines[1].X2) < 0.01f);
    }

    [Fact(DisplayName = "A final with lanes and a note should print them on two lines between the finalists")]
    public void Place_ShouldWrapTheFinalsNote()
    {
        // Arrange
        var model = BracketModelFactory.Create(8);
        var notes = new Dictionary<(int Round, int Match), BracketMatchNote>(model.Notes)
        {
            [(2, 0)] = new("Lanes 45-46", "Roll-off not entered"),
        };

        // Act
        var placement = BracketDrawing.Place(model with { Notes = notes }, Width, Height);

        // Assert
        var lanes = placement.Texts.Single(text => text.Text == "Lanes 45-46");
        var note = placement.Texts.Single(text => text.Text == "Roll-off not entered" && text.Baseline > lanes.Baseline
            && Math.Abs(text.Left + (text.Width / 2) - (Width / 2)) < 0.1f);
        note.Width.ShouldBeLessThan(Width / 5);
    }

    [Fact(DisplayName = "Nothing bowled should leave every line uncolored")]
    public void Place_ShouldLeaveLinesOpen_BeforeBowling()
    {
        // Arrange
        var model = BracketModelFactory.Create(8, played: false);

        // Act
        var placement = BracketDrawing.Place(model, Width, Height);

        // Assert
        placement.Lines.ShouldAllBe(line => line.Kind == BracketLineKind.Open);
    }

    [Theory(DisplayName = "A roll-off place should show last names for two and a count for more")]
    [InlineData(2, "#32 Blackwater / Pinecroft")]
    [InlineData(3, "#32 3 bowlers")]
    public void Place_ShouldLabelRollOff(int tied, string expected)
    {
        // Arrange: seed 32 of 35 is still to be rolled off, in an opening match.
        var model = BracketModelFactory.Create(35, played: false, lanes: false);
        var place = model.Rounds[0].ToList().FindIndex(slot => slot?.Seed == 32);
        var opening = model.Rounds[0].ToArray();
        opening[place] = new BracketSlot(32, RollOff: [.. TiedNames.Take(tied)]);

        // Act
        var placement = BracketDrawing.Place(model with { Rounds = [opening, .. model.Rounds.Skip(1)] }, Width, Height);

        // Assert
        placement.Texts.Select(text => text.Text).ShouldContain(expected);
        placement.Texts.Select(text => text.Text).ShouldContain("Roll-off");
    }
}