using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentPaidEntryCountTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 20, 12, 0, 0, 0, 0, TimeSpan.Zero);

    private static Tournament CompletedBaker()
        => TournamentFactory.Create(tournamentType: TournamentType.Baker, status: TournamentStatus.Completed);

    [Theory(DisplayName = "RecordPaidEntryCount should store the count and the copy time for a Baker")]
    [InlineData(0, TestDisplayName = "No paid check-ins")]
    [InlineData(48, TestDisplayName = "Paid check-ins")]
    public void RecordPaidEntryCount_ShouldStoreCountAndTime(int count)
    {
        // Arrange
        var tournament = CompletedBaker();

        // Act
        var result = tournament.RecordPaidEntryCount(count, Now);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.PaidEntryCount.ShouldBe(count);
        tournament.PaidEntryCountCopiedAtUtc.ShouldBe(Now);
    }

    [Fact(DisplayName = "RecordPaidEntryCount should overwrite an earlier count")]
    public void RecordPaidEntryCount_ShouldOverwrite()
    {
        // Arrange
        var tournament = CompletedBaker();
        tournament.RecordPaidEntryCount(10, Now);

        // Act
        tournament.RecordPaidEntryCount(12, Now.AddDays(1));

        // Assert
        tournament.PaidEntryCount.ShouldBe(12);
        tournament.PaidEntryCountCopiedAtUtc.ShouldBe(Now.AddDays(1));
    }

    [Fact(DisplayName = "RecordPaidEntryCount should return an error when the count is negative")]
    public void RecordPaidEntryCount_ShouldReturnError_WhenNegative()
    {
        // Arrange
        var tournament = CompletedBaker();

        // Act
        var result = tournament.RecordPaidEntryCount(-1, Now);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.PaidEntryCountNegative);
        tournament.PaidEntryCount.ShouldBeNull();
    }

    [Theory(DisplayName = "RecordPaidEntryCount should return an error when the tournament is not a Baker")]
    [InlineData("Singles", TestDisplayName = "Singles")]
    [InlineData("Doubles", TestDisplayName = "Doubles")]
    [InlineData("Trios", TestDisplayName = "Trios")]
    public void RecordPaidEntryCount_ShouldReturnError_WhenNotBaker(string type)
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            tournamentType: TournamentType.FromName(type), status: TournamentStatus.Completed);

        // Act
        var result = tournament.RecordPaidEntryCount(10, Now);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.PaidEntryCountNotBaker);
    }

    [Fact(DisplayName = "RecordPaidEntryCount should return NotFinished for a Scheduled Baker")]
    public void RecordPaidEntryCount_ShouldReturnError_WhenScheduled()
    {
        // Arrange
        var tournament = TournamentFactory.Create(tournamentType: TournamentType.Baker);

        // Act
        var result = tournament.RecordPaidEntryCount(10, Now);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.NotFinished);
    }
}
