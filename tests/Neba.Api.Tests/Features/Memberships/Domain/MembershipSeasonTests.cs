using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Memberships.Domain;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipSeasonTests
{
    private static readonly SeasonId Combined = SeasonId.New();
    private static readonly SeasonId Later = SeasonId.New();

    private static (SeasonId Id, DateOnly StartDate, DateOnly EndDate) Season(SeasonId id, int startYear, int endYear)
        => (id, new DateOnly(startYear, 1, 1), new DateOnly(endYear, 12, 31));

    [Fact(DisplayName = "For should pick the season that ends in the year")]
    public void For_ShouldPickSeasonEndingInYear()
    {
        // Arrange
        var seasons = new[] { Season(Combined, 2020, 2021), Season(Later, 2022, 2022) };

        // Act
        var season = MembershipSeason.For(seasons, 2022);

        // Assert
        season.ShouldBe(Later);
    }

    [Fact(DisplayName = "For should pick the season that covers the year when none ends in it")]
    public void For_ShouldPickCoveringSeason_WhenNoneEndsInYear()
    {
        // Arrange
        var seasons = new[] { Season(Combined, 2020, 2021), Season(Later, 2022, 2022) };

        // Act
        var season = MembershipSeason.For(seasons, 2020);

        // Assert
        season.ShouldBe(Combined);
    }

    [Fact(DisplayName = "For should prefer a season that ends in the year over one that only covers it")]
    public void For_ShouldPreferEndingSeason_WhenBothExist()
    {
        // Arrange
        var seasons = new[] { Season(Later, 2025, 2026), Season(Combined, 2024, 2025) };

        // Act
        var season = MembershipSeason.For(seasons, 2025);

        // Assert
        season.ShouldBe(Combined);
    }

    [Fact(DisplayName = "For should be null when no season touches the year")]
    public void For_ShouldBeNull_WhenNoSeasonTouchesYear()
    {
        // Arrange
        var seasons = new[] { Season(Combined, 2020, 2021) };

        // Act
        var season = MembershipSeason.For(seasons, 1999);

        // Assert
        season.ShouldBeNull();
    }
}
