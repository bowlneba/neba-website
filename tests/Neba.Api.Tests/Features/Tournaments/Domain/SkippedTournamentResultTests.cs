using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SkippedTournamentResultTests
{
    private static SkippedTournamentResult Make(SkippedResultDefinition d)
        => SkippedTournamentResultFactory.Create(d);

    [Fact(DisplayName = "Create should copy every field from the definition")]
    public void Create_ShouldCopyEveryField()
    {
        // Arrange
        var definition = SkippedResultDefinitionFactory.Create(
            legacyBowlerId: 200_010, reason: SkippedResultReason.Rejected, rowCount: 1, softwarePrizeMoney: 75.25m, errorCode: "TournamentResult.Place.Invalid");

        // Act
        var row = Make(definition);

        // Assert
        row.LegacyBowlerId.ShouldBe(200_010);
        row.Reason.ShouldBe(SkippedResultReason.Rejected);
        row.RowCount.ShouldBe(1);
        row.SoftwarePrizeMoney.ShouldBe(75.25m);
        row.ErrorCode.ShouldBe("TournamentResult.Place.Invalid");
    }

    [Theory(DisplayName = "Create should refuse a legacy bowler id of zero or less")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public void Create_ShouldRefuseLegacyBowlerId_WhenNotPositive(int legacyBowlerId)
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(legacyBowlerId, SkippedResultReason.UnmappedBowler, 1, 10m, null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.LegacyBowlerId.Invalid");
    }

    [Theory(DisplayName = "Create should refuse a row count of zero or less")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public void Create_ShouldRefuseRowCount_WhenNotPositive(int rowCount)
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(200_001, SkippedResultReason.UnmappedBowler, rowCount, 10m, null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.RowCount.Invalid");
    }

    [Fact(DisplayName = "Create should refuse negative Software prize money")]
    public void Create_ShouldRefusePrizeMoney_WhenNegative()
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(200_001, SkippedResultReason.UnmappedBowler, 1, -0.01m, null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.SoftwarePrizeMoney.Invalid");
    }

    [Fact(DisplayName = "Create should accept zero Software prize money")]
    public void Create_ShouldAcceptZeroPrizeMoney()
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(200_001, SkippedResultReason.UnmappedBowler, 1, 0m, null);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "Create should refuse Software prize money over 9,999,999.99")]
    public void Create_ShouldRefusePrizeMoney_WhenOverMaximum()
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(200_001, SkippedResultReason.UnmappedBowler, 1, 10_000_000m, null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.SoftwarePrizeMoney.Invalid");
    }

    [Fact(DisplayName = "Create should require an error code for a Rejected row")]
    public void Create_ShouldRequireErrorCode_WhenRejected()
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(200_001, SkippedResultReason.Rejected, 1, 10m, " ");

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.ErrorCode.Required");
    }

    [Theory(DisplayName = "Create should refuse an error code for any other reason")]
    [InlineData("UnmappedBowler", TestDisplayName = "Unmapped bowler")]
    [InlineData("DuplicateRows", TestDisplayName = "Duplicate rows")]
    [InlineData("CannotBePlaced", TestDisplayName = "Cannot be placed")]
    public void Create_ShouldRefuseErrorCode_WhenNotRejected(string reasonName)
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(200_001, SkippedResultReason.FromName(reasonName), 1, 10m, "X.Y");

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.ErrorCode.NotAllowed");
    }

    [Fact(DisplayName = "Create should refuse an error code longer than 100 characters")]
    public void Create_ShouldRefuseErrorCode_WhenTooLong()
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(200_001, SkippedResultReason.Rejected, 1, 10m, new string('x', 101));

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.ErrorCode.TooLong");
    }

    [Fact(DisplayName = "Create should accept an error code of exactly 100 characters")]
    public void Create_ShouldAcceptErrorCode_WhenExactlyMaximum()
    {
        // Arrange & Act
        var result = SkippedTournamentResult.Create(200_001, SkippedResultReason.Rejected, 1, 10m, new string('x', 100));

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "Update should apply a valid definition and refuse an invalid one without changing the row")]
    public void Update_ShouldApplyValid_AndRefuseInvalidWithoutChange()
    {
        // Arrange
        var row = Make(SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001, softwarePrizeMoney: 100m));

        // Act
        var valid = row.Update(SkippedResultReason.DuplicateRows, 2, 300m, null);
        var invalid = row.Update(SkippedResultReason.CannotBePlaced, 0, 999m, null);

        // Assert
        valid.IsError.ShouldBeFalse();
        invalid.IsError.ShouldBeTrue();
        row.Reason.ShouldBe(SkippedResultReason.DuplicateRows);
        row.RowCount.ShouldBe(2);
        row.SoftwarePrizeMoney.ShouldBe(300m);
        row.LegacyBowlerId.ShouldBe(200_001);
    }
}