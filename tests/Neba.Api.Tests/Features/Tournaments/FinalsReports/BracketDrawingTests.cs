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
        placement.Lines.Count(line => Math.Abs(line.X1 - line.X2) < 0.01f).ShouldBe(Math.Max(fieldSize - 2, 0));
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
            .Where(text => text.Kind == BracketTextKind.Name && char.IsAsciiDigit(text.Text[0]))
            .Select(text => text.Text.Split(' '))
            .ToList();
        seeded.Count.ShouldBe(fieldSize);
        seeded.Where(words => words.Length == 2)
            .Select(words => int.Parse(words[0], CultureInfo.InvariantCulture))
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
        placement.Lines.ShouldNotContain(line =>
            line.Thickness < 1
            && Math.Min(line.X1, line.X2) < right && Math.Max(line.X1, line.X2) > left
            && Math.Min(line.Y1, line.Y2) < bottom && Math.Max(line.Y1, line.Y2) > top);
    }

    [Theory(DisplayName = "A roll-off place should show last names for two and a count for more")]
    [InlineData(2, "32 Blackwater / Pinecroft")]
    [InlineData(3, "32 3 bowlers")]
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