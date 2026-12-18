using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxPayCountRulesTests
{
    [Fact(DisplayName = "Gap should be Unfinished for a Scheduled tournament")]
    public void Gap_ShouldBeUnfinished_WhenScheduled()
    {
        // Arrange
        var facts = TaxPayTournamentFactsFactory.Create(status: TournamentStatus.Scheduled);

        // Act
        var gap = TaxPayCountRules.Gap(facts);

        // Assert
        gap.ShouldBe(TaxPayCountGap.Unfinished);
    }

    [Fact(DisplayName = "Gap should be NoResults for a finished tournament with no results")]
    public void Gap_ShouldBeNoResults_WhenNoResultsRecorded()
    {
        // Arrange
        var facts = TaxPayTournamentFactsFactory.Create(resultsRecorded: false, entries: 0);

        // Act
        var gap = TaxPayCountRules.Gap(facts);

        // Assert
        gap.ShouldBe(TaxPayCountGap.NoResults);
    }

    [Fact(DisplayName = "Gap should be CountMissing for a Baker with a null count")]
    public void Gap_ShouldBeCountMissing_WhenBakerHasNoCount()
    {
        // Arrange
        var facts = TaxPayTournamentFactsFactory.CreateBakerCountMissing();

        // Act
        var gap = TaxPayCountRules.Gap(facts);

        // Assert
        gap.ShouldBe(TaxPayCountGap.CountMissing);
    }

    [Fact(DisplayName = "Gap should be null for a Baker with a count of 0")]
    public void Gap_ShouldBeNull_WhenBakerCountIsZero()
    {
        // Arrange
        var facts = TaxPayTournamentFactsFactory.Create(type: TournamentType.Baker, entries: 0);

        // Act
        var gap = TaxPayCountRules.Gap(facts);

        // Assert
        gap.ShouldBeNull();
    }

    [Fact(DisplayName = "Gap should be null for a Completed tournament with entries")]
    public void Gap_ShouldBeNull_WhenCompletedWithEntries()
    {
        // Arrange
        var facts = TaxPayTournamentFactsFactory.Create();

        // Act
        var gap = TaxPayCountRules.Gap(facts);

        // Assert
        gap.ShouldBeNull();
    }

    [Fact(DisplayName = "Gap should be null for a Cancelled tournament")]
    public void Gap_ShouldBeNull_WhenCancelled()
    {
        // Arrange
        var facts = TaxPayTournamentFactsFactory.Create(status: TournamentStatus.Cancelled, resultsRecorded: false);

        // Act
        var gap = TaxPayCountRules.Gap(facts);

        // Assert
        gap.ShouldBeNull();
    }

    [Fact(DisplayName = "Total should add Completed and Truncated tournaments only")]
    public void Total_ShouldAddCompletedAndTruncatedOnly()
    {
        // Arrange
        TaxPayTournamentFacts[] facts =
        [
            TaxPayTournamentFactsFactory.Create(entries: 10),
            TaxPayTournamentFactsFactory.Create(status: TournamentStatus.Truncated, entries: 5),
            TaxPayTournamentFactsFactory.Create(status: TournamentStatus.Cancelled, entries: 100),
            TaxPayTournamentFactsFactory.Create(status: TournamentStatus.Scheduled, entries: 100),
            TaxPayTournamentFactsFactory.CreateBakerCountMissing()
        ];

        // Act
        var total = TaxPayCountRules.Total(facts);

        // Assert
        total.ShouldBe(15);
    }

    [Fact(DisplayName = "IsFinal should be false when any tournament has a gap")]
    public void IsFinal_ShouldBeFalse_WhenAnyTournamentHasGap()
    {
        // Arrange
        TaxPayTournamentFacts[] facts = [TaxPayTournamentFactsFactory.Create(), TaxPayTournamentFactsFactory.CreateBakerCountMissing()];

        // Act
        var final = TaxPayCountRules.IsFinal(facts);

        // Assert
        final.ShouldBeFalse();
    }

    [Fact(DisplayName = "IsFinal should be true with no tournaments")]
    public void IsFinal_ShouldBeTrue_WhenNoTournaments()
    {
        // Arrange

        // Act
        var final = TaxPayCountRules.IsFinal([]);

        // Assert
        final.ShouldBeTrue();
    }

    [Theory(DisplayName = "IsMarked should be true only when the stored count differs from the current total")]
    [InlineData(40, 41, true, TestDisplayName = "More entries now")]
    [InlineData(40, 39, true, TestDisplayName = "Fewer entries now")]
    [InlineData(40, 40, false, TestDisplayName = "Same")]
    public void IsMarked_ShouldCompareCounts(int stored, int current, bool expected)
    {
        // Arrange

        // Act
        var marked = TaxPayCountRules.IsMarked(stored, current);

        // Assert
        marked.ShouldBe(expected);
    }

    [Theory(DisplayName = "AnyMarked should be true when any stored count differs")]
    [InlineData(40, 40, false, TestDisplayName = "All match")]
    [InlineData(40, 39, true, TestDisplayName = "One differs")]
    public void AnyMarked_ShouldBeTrue_WhenAnyCountDiffers(int first, int second, bool expected)
    {
        // Arrange

        // Act
        var marked = TaxPayCountRules.AnyMarked([first, second], 40);

        // Assert
        marked.ShouldBe(expected);
    }
}
