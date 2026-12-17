using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentSkippedResultsTests
{
    [Fact(DisplayName = "ReplaceSkippedResults should add a row for each definition")]
    public void ReplaceSkippedResults_ShouldAddRows_WhenNoneStored()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);
        var definitions = SkippedResultDefinitionFactory.Bogus(3);

        // Act
        var result = tournament.ReplaceSkippedResults(definitions);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.SkippedResults.Select(s => s.LegacyBowlerId)
            .ShouldBe(definitions.Select(d => d.LegacyBowlerId), ignoreOrder: true);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should update a stored row in place when its legacy bowler id is skipped again")]
    public void ReplaceSkippedResults_ShouldUpdateInPlace_WhenLegacyIdMatches()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);
        tournament.ReplaceSkippedResults([SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001, softwarePrizeMoney: 100m)]);
        var original = tournament.SkippedResults.Single();

        // Act
        tournament.ReplaceSkippedResults(
        [
            SkippedResultDefinitionFactory.Create(
                legacyBowlerId: 200_001, bowlerId: BowlerId.New(), reason: SkippedResultReason.DuplicateRows, rowCount: 2, softwarePrizeMoney: 400m)
        ]);

        // Assert - the same instance, so EF updates the row instead of deleting and re-adding the same key.
        var row = tournament.SkippedResults.ShouldHaveSingleItem();
        row.ShouldBeSameAs(original);
        row.Reason.ShouldBe(SkippedResultReason.DuplicateRows);
        row.RowCount.ShouldBe(2);
        row.SoftwarePrizeMoney.ShouldBe(400m);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should remove a stored row whose legacy bowler id is no longer skipped")]
    public void ReplaceSkippedResults_ShouldRemoveRow_WhenNoLongerSkipped()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);
        tournament.ReplaceSkippedResults(
        [
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001),
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_002)
        ]);

        // Act
        tournament.ReplaceSkippedResults([SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_002)]);

        // Assert
        tournament.SkippedResults.ShouldHaveSingleItem().LegacyBowlerId.ShouldBe(200_002);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should clear every row when given an empty list")]
    public void ReplaceSkippedResults_ShouldClear_WhenEmpty()
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            status: TournamentStatus.Completed, skippedResults: SkippedResultDefinitionFactory.Bogus(2));

        // Act
        var result = tournament.ReplaceSkippedResults([]);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.SkippedResults.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ReplaceSkippedResults should remove the stored result of a skipped bowler who maps to a website bowler, and keep the others")]
    public void ReplaceSkippedResults_ShouldRemoveResult_WhenSkippedBowlerIsMapped()
    {
        // Arrange
        var skippedBowler = BowlerId.New();
        var keptBowler = BowlerId.New();
        var tournament = TournamentFactory.Create(
            status: TournamentStatus.Completed,
            results:
            [
                TournamentResultFactory.Create(bowlerId: skippedBowler, place: 1),
                TournamentResultFactory.Create(bowlerId: keptBowler, place: 2)
            ]);

        // Act
        tournament.ReplaceSkippedResults(
            [SkippedResultDefinitionFactory.Create(bowlerId: skippedBowler, reason: SkippedResultReason.DuplicateRows, rowCount: 2)]);

        // Assert
        tournament.Results.ShouldHaveSingleItem().BowlerId.ShouldBe(keptBowler);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should leave every result when the skipped row has no website bowler")]
    public void ReplaceSkippedResults_ShouldKeepResults_WhenBowlerIdIsNull()
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            status: TournamentStatus.Completed,
            results: [TournamentResultFactory.Create(place: 1), TournamentResultFactory.Create(place: 2)]);

        // Act
        tournament.ReplaceSkippedResults([SkippedResultDefinitionFactory.Create(bowlerId: null)]);

        // Assert
        tournament.Results.Count.ShouldBe(2);
        tournament.SkippedResults.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "ReplaceSkippedResults should pass through the child's error and change nothing when any row is invalid")]
    public void ReplaceSkippedResults_ShouldChangeNothing_WhenAnyDefinitionInvalid()
    {
        // Arrange
        var bowler = BowlerId.New();
        var tournament = TournamentFactory.Create(
            status: TournamentStatus.Completed,
            results: [TournamentResultFactory.Create(bowlerId: bowler)],
            skippedResults: [SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001)]);

        // Act
        var result = tournament.ReplaceSkippedResults(
        [
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_002, bowlerId: bowler, reason: SkippedResultReason.DuplicateRows, rowCount: 2),
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_003, rowCount: 0)
        ]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.RowCount.Invalid");
        tournament.SkippedResults.ShouldHaveSingleItem().LegacyBowlerId.ShouldBe(200_001);
        tournament.Results.ShouldHaveSingleItem().BowlerId.ShouldBe(bowler);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should refuse two rows for the same legacy bowler")]
    public void ReplaceSkippedResults_ShouldReturnDuplicated_WhenLegacyIdRepeats()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);

        // Act
        var result = tournament.ReplaceSkippedResults(
        [
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001),
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001, reason: SkippedResultReason.CannotBePlaced)
        ]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.SkippedResult.Duplicated");
        tournament.SkippedResults.ShouldBeEmpty();
    }

    [Theory(DisplayName = "ReplaceSkippedResults should return Tournament.NotFinalized for a Scheduled or Cancelled tournament")]
    [InlineData("Scheduled", TestDisplayName = "Scheduled")]
    [InlineData("Cancelled", TestDisplayName = "Cancelled")]
    public void ReplaceSkippedResults_ShouldReturnNotFinalized_WhenNotFinalized(string statusName)
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.FromName(statusName));

        // Act
        var result = tournament.ReplaceSkippedResults([SkippedResultDefinitionFactory.Create()]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.NotFinalized");
        tournament.SkippedResults.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SkippedResults should support Add, as EF's collection fixup requires")]
    public void SkippedResults_ShouldSupportAdd_ForEfFixup()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var mutable = (ICollection<SkippedTournamentResult>)tournament.SkippedResults;

        // Act & Assert - a fixed-size array throws NotSupportedException here instead
        Should.NotThrow(() => mutable.Add(SkippedTournamentResultFactory.Create()));
    }

    [Theory(DisplayName = "A result removed by a skip should come back with the scholarship mark it had")]
    [InlineData(2009, false, TestDisplayName = "Minor's mark cleared by staff")]
    [InlineData(2007, true, TestDisplayName = "Mark set by staff on a bowler 18 by the tournament")]
    public void UpsertResult_ShouldKeepScholarshipMark_WhenResultWasRemovedBySkip(int birthYear, bool mark)
    {
        // Arrange
        var bowler = BowlerId.New();
        var born = new DateOnly(birthYear, 6, 1);
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);
        tournament.UpsertResult(bowler, 1, 500m, 10, born, legacyBowlerId: 200_001);
        tournament.SetResultScholarship(bowler, mark, born);
        var skip = SkippedResultDefinitionFactory.Create(
            legacyBowlerId: 200_001, bowlerId: bowler, reason: SkippedResultReason.DuplicateRows, rowCount: 2);
        tournament.ReplaceSkippedResults([skip]);
        tournament.ReplaceSkippedResults([skip]);

        // Act - the Software row is fixed; the sync adds results before it replaces the skipped rows.
        tournament.UpsertResult(bowler, 1, 500m, 10, born, legacyBowlerId: 200_001);
        tournament.ReplaceSkippedResults([]);

        // Assert
        tournament.Results.ShouldHaveSingleItem().IsScholarship.ShouldBe(mark);
    }
}
