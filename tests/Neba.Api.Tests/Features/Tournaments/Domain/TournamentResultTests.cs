using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.TournamentResult")]
public sealed class TournamentResultTests
{
    private static readonly BowlerId ValidBowlerId = BowlerId.New();
    private const int ValidPlace = 1;
    private const decimal ValidPrizeMoney = 100m;
    private const int ValidPoints = 10;

    [Fact(DisplayName = "Create returns a TournamentResult with a new Id")]
    public void Create_ShouldReturnTournamentResult_WithNewId()
    {
        // Arrange & Act
        var result = TournamentResult.Create(ValidBowlerId, ValidPlace, ValidPrizeMoney, ValidPoints);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Id.ShouldNotBe(default);
    }

    [Fact(DisplayName = "Create returns a TournamentResult with the correct BowlerId, Place, PrizeMoney, and Points")]
    public void Create_ShouldReturnTournamentResult_WithCorrectValues()
    {
        // Arrange & Act
        var result = TournamentResult.Create(ValidBowlerId, ValidPlace, ValidPrizeMoney, ValidPoints);

        // Assert
        result.IsError.ShouldBeFalse();

        var tournamentResult = result.Value;
        tournamentResult.BowlerId.ShouldBe(ValidBowlerId);
        tournamentResult.Place.ShouldBe(ValidPlace);
        tournamentResult.PrizeMoney.ShouldBe(ValidPrizeMoney);
        tournamentResult.Points.ShouldBe(ValidPoints);
    }

    [Fact(DisplayName = "Create returns a TournamentResult when PrizeMoney and Points are zero")]
    public void Create_ShouldReturnTournamentResult_WhenPrizeMoneyAndPointsAreZero()
    {
        // Arrange & Act
        var result = TournamentResult.Create(ValidBowlerId, ValidPlace, prizeMoney: 0m, points: 0);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.PrizeMoney.ShouldBe(0m);
        result.Value.Points.ShouldBe(0);
    }

    [Theory(DisplayName = "Create returns TournamentResult.Place.Invalid when the place is not positive")]
    [InlineData(0, TestDisplayName = "Place of 0 should be invalid")]
    [InlineData(-1, TestDisplayName = "Place of -1 should be invalid")]
    public void Create_ShouldReturnError_WhenPlaceIsNotPositive(int place)
    {
        // Arrange & Act
        var result = TournamentResult.Create(ValidBowlerId, place, ValidPrizeMoney, ValidPoints);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentResult.Place.Invalid");
    }

    [Fact(DisplayName = "Create error metadata contains Place when the place is invalid")]
    public void Create_ShouldIncludePlaceInMetadata_WhenPlaceIsInvalid()
    {
        // Arrange
        const int place = 0;

        // Act
        var result = TournamentResult.Create(ValidBowlerId, place, ValidPrizeMoney, ValidPoints);

        // Assert
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata.ShouldContainKey("Place");
        result.FirstError.Metadata["Place"].ShouldBe(place);
    }

    [Fact(DisplayName = "Create returns TournamentResult.PrizeMoney.Invalid when the prize money is negative")]
    public void Create_ShouldReturnError_WhenPrizeMoneyIsNegative()
    {
        // Arrange
        const decimal prizeMoney = -0.01m;

        // Act
        var result = TournamentResult.Create(ValidBowlerId, ValidPlace, prizeMoney, ValidPoints);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentResult.PrizeMoney.Invalid");
    }

    [Fact(DisplayName = "Create error metadata contains PrizeMoney when the prize money is invalid")]
    public void Create_ShouldIncludePrizeMoneyInMetadata_WhenPrizeMoneyIsInvalid()
    {
        // Arrange
        const decimal prizeMoney = -0.01m;

        // Act
        var result = TournamentResult.Create(ValidBowlerId, ValidPlace, prizeMoney, ValidPoints);

        // Assert
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata.ShouldContainKey("PrizeMoney");
        result.FirstError.Metadata["PrizeMoney"].ShouldBe(prizeMoney);
    }

    [Fact(DisplayName = "Create returns TournamentResult.Points.Invalid when the points are negative")]
    public void Create_ShouldReturnError_WhenPointsAreNegative()
    {
        // Arrange
        const int points = -1;

        // Act
        var result = TournamentResult.Create(ValidBowlerId, ValidPlace, ValidPrizeMoney, points);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentResult.Points.Invalid");
    }

    [Fact(DisplayName = "Create error metadata contains Points when the points are invalid")]
    public void Create_ShouldIncludePointsInMetadata_WhenPointsAreInvalid()
    {
        // Arrange
        const int points = -1;

        // Act
        var result = TournamentResult.Create(ValidBowlerId, ValidPlace, ValidPrizeMoney, points);

        // Assert
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata.ShouldContainKey("Points");
        result.FirstError.Metadata["Points"].ShouldBe(points);
    }

    [Theory(DisplayName = "Only a bowler under 18 on January 1 of the tax year may take scholarship money")]
    [InlineData("2008-01-02", true, TestDisplayName = "Turns 18 on January 2")]
    [InlineData("2008-01-01", false, TestDisplayName = "Turns 18 on January 1")]
    [InlineData(null, false, TestDisplayName = "No birth date")]
    public void AllowsScholarship_ShouldUseAgeOnJanuaryFirst(string? born, bool expected)
    {
        // Arrange
        DateOnly? dateOfBirth = born is null ? null : DateOnly.Parse(born, System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var allowed = TournamentResult.AllowsScholarship(dateOfBirth, 2026);

        // Assert
        allowed.ShouldBe(expected);
    }

    [Fact(DisplayName = "A result that paid nothing should not be marked as scholarship")]
    public void SetScholarship_ShouldRefuse_WhenNoPrizeMoney()
    {
        // Arrange
        var result = TournamentResultFactory.Create(prizeMoney: 0m);

        // Act
        var set = result.SetScholarship(true, new DateOnly(2010, 1, 1), 2026);

        // Assert
        set.FirstError.ShouldBe(TournamentResultErrors.NoPrizeMoney);
        result.IsScholarship.ShouldBeFalse();
    }

    [Fact(DisplayName = "A sync update should keep the scholarship mark")]
    public void Update_ShouldKeepScholarshipMark()
    {
        // Arrange
        var result = TournamentResultFactory.Create(prizeMoney: 100m);
        result.SetScholarship(true, new DateOnly(2010, 1, 1), 2026);

        // Act
        result.Update(2, 150m, 10);

        // Assert
        result.IsScholarship.ShouldBeTrue();
    }

    [Theory(DisplayName = "A new result should start as scholarship only for a bowler under 18 on the end date")]
    [InlineData("2008-06-08", true, TestDisplayName = "Turns 18 the day after")]
    [InlineData("2008-06-07", false, TestDisplayName = "Turns 18 on the end date")]
    [InlineData(null, false, TestDisplayName = "No birth date")]
    public void StartAsScholarshipIfMinor_ShouldUseAgeOnEndDate(string? born, bool expected)
    {
        // Arrange
        DateOnly? dateOfBirth = born is null ? null : DateOnly.Parse(born, System.Globalization.CultureInfo.InvariantCulture);
        var result = TournamentResultFactory.Create();

        // Act
        result.StartAsScholarshipIfMinor(dateOfBirth, new DateOnly(2026, 6, 7));

        // Assert
        result.IsScholarship.ShouldBe(expected);
    }
}
