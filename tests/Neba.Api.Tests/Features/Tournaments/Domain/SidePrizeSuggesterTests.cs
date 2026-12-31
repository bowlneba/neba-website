using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SidePrizeSuggesterTests
{
    private static readonly BowlerId Top = BowlerId.New();
    private static readonly BowlerId Missed = BowlerId.New();
    private static readonly BowlerId AtLarge = BowlerId.New();
    private static readonly BowlerId SideCut = BowlerId.New();
    private static readonly BowlerId Next = BowlerId.New();
    private static readonly HashSet<BowlerId> NoMinors = [];

    private static List<QualifyingPerformance> Order(params (BowlerId Id, int Total)[] bowlers)
        => [.. bowlers.Select(b => SuggestionInputFactory.Performance(b.Id, b.Total))];

    private static BowlerId? Winner(SidePrizeSuggestions suggestions, SidePrizeKind kind)
        => suggestions.Prizes.Where(p => p.Kind == kind).Select(p => (BowlerId?)p.BowlerId).SingleOrDefault();

    [Fact(DisplayName = "Suggest should give the high qualifier, first out and high side cut")]
    public void Suggest_ShouldGiveEachPrize()
    {
        // Arrange
        var input = SuggestionInputFactory.Create(
            order: Order((Top, 1100), (AtLarge, 1050), (SideCut, 1000), (Next, 990)),
            finalistIds: new HashSet<BowlerId> { Top },
            sideCutNames: new Dictionary<BowlerId, string> { [SideCut] = "Senior", [Next] = "Senior" });

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, NoMinors);

        // Assert
        Winner(suggestions, SidePrizeKind.HighQualifier).ShouldBe(Top);
        Winner(suggestions, SidePrizeKind.Ball).ShouldBe(AtLarge);
        Winner(suggestions, SidePrizeKind.HighSideCut).ShouldBe(SideCut);
        suggestions.Candidates.Select(c => c.BowlerId).ShouldBe([SideCut, Next]);
    }

    // The three rows of the roll call table: Missed is a side cut bowler who made the finals and did not show.
    [Fact(DisplayName = "First out should go to a squad or at large bowler who missed roll call")]
    public void Suggest_ShouldGiveBallToAbsentee_WhenInOnScore()
    {
        // Arrange
        var input = SuggestionInputFactory.Create(
            order: Order((Top, 1100), (Missed, 1050), (AtLarge, 1040)),
            finalistIds: new HashSet<BowlerId> { Top, AtLarge });

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, NoMinors);

        // Assert
        Winner(suggestions, SidePrizeKind.Ball).ShouldBe(Missed);
    }

    [Fact(DisplayName = "First out should skip a side cut only absentee")]
    public void Suggest_ShouldSkipSideCutOnlyAbsentee()
    {
        // Arrange
        var input = SuggestionInputFactory.Create(
            order: Order((Top, 1100), (AtLarge, 1010), (Missed, 1000), (Next, 990)),
            finalistIds: new HashSet<BowlerId> { Top, Next },
            sideCutOnlyIds: new HashSet<BowlerId> { Missed, Next });

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, NoMinors);

        // Assert
        Winner(suggestions, SidePrizeKind.Ball).ShouldBe(AtLarge);
    }

    [Fact(DisplayName = "First out should go to the bowler behind the replacement when the side cut is used up")]
    public void Suggest_ShouldGiveBallBehindReplacement()
    {
        // Arrange
        var input = SuggestionInputFactory.Create(
            order: Order((Top, 1100), (AtLarge, 1050), (Next, 1040), (Missed, 1000)),
            finalistIds: new HashSet<BowlerId> { Top, AtLarge },
            sideCutOnlyIds: new HashSet<BowlerId> { Missed });

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, NoMinors);

        // Assert
        Winner(suggestions, SidePrizeKind.Ball).ShouldBe(Next);
    }

    [Fact(DisplayName = "High side cut should suggest every bowler tied for best")]
    public void Suggest_ShouldSuggestTiedSideCutWinners()
    {
        // Arrange
        var input = SuggestionInputFactory.Create(
            order: Order((Top, 1100), (AtLarge, 1050), (SideCut, 1000), (Next, 1000)),
            finalistIds: new HashSet<BowlerId> { Top },
            sideCutNames: new Dictionary<BowlerId, string> { [SideCut] = "Senior", [Next] = "Women" });

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, new HashSet<BowlerId> { Next });

        // Assert
        var winners = suggestions.Prizes.Where(p => p.Kind == SidePrizeKind.HighSideCut).ToList();
        winners.Select(p => p.BowlerId).ShouldBe([SideCut, Next]);
        winners.Single(p => p.BowlerId == Next).IsScholarship.ShouldBeTrue();
    }

    [Theory(DisplayName = "Place money above the high qualifier amount puts the top seed in the money")]
    [InlineData(75, true)]
    [InlineData(500, false)]
    public void Suggest_ShouldNotCountHighQualifierCashAsPlaceMoney(decimal money, bool ballToTop)
    {
        // Arrange
        var input = SuggestionInputFactory.Create(
            order: Order((Top, 1100), (AtLarge, 1050)),
            results: [new SuggestionResult(Top, 9, money)]);

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, NoMinors);

        // Assert
        Winner(suggestions, SidePrizeKind.Ball).ShouldBe(ballToTop ? Top : AtLarge);
    }

    [Fact(DisplayName = "A saved first out winner should not be suggested for high side cut")]
    public void Suggest_ShouldHonorSavedFirstOut()
    {
        // Arrange
        var input = SuggestionInputFactory.Create(
            order: Order((Top, 1100), (AtLarge, 1050), (SideCut, 1000), (Next, 990)),
            finalistIds: new HashSet<BowlerId> { Top },
            sideCutNames: new Dictionary<BowlerId, string> { [SideCut] = "Senior", [Next] = "Senior" },
            saved: [SidePrizeDefinitionFactory.Ball(SideCut)]);

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, NoMinors);

        // Assert
        Winner(suggestions, SidePrizeKind.HighSideCut).ShouldBe(Next);
    }

    [Theory(DisplayName = "Team events should get only the title cash suggestions")]
    [InlineData("Doubles")]
    [InlineData("Trios")]
    public void Suggest_ShouldOnlySuggestTitleCash_ForTeams(string type)
    {
        // Arrange
        var input = SuggestionInputFactory.Create(
            TournamentType.FromName(type),
            order: Order((Top, 1100)),
            titleEligible: true,
            cashTitleIds: new HashSet<BowlerId> { Top },
            titleCashAmount: 125m);

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, new HashSet<BowlerId> { Top });

        // Assert
        var prize = suggestions.Prizes.ShouldHaveSingleItem();
        prize.Kind.ShouldBe(SidePrizeKind.TitleEntryCash);
        prize.Amount.ShouldBe(125m);
        prize.IsScholarship.ShouldBeTrue();
        suggestions.Candidates.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A tournament with no title should suggest no title cash")]
    public void Suggest_ShouldSkipTitleCash_WhenNotTitleEligible()
    {
        // Arrange
        var input = SuggestionInputFactory.Create(cashTitleIds: new HashSet<BowlerId> { Top });

        // Act
        var suggestions = SidePrizeSuggester.Suggest(input, NoMinors);

        // Assert
        suggestions.Prizes.ShouldBeEmpty();
    }
}
