using Microsoft.Extensions.Time.Testing;

using Neba.ServiceDefaults.Time;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Website.Tests.Tournaments.Schedule;

[UnitTest]
[Component("Website.Tournaments.Schedule.SeasonTournamentViewModel")]
public sealed class SeasonTournamentViewModelTests
{
    [Fact(DisplayName = "Should identify multi day and single day tournaments correctly")]
    public void IsMultiDay_ShouldReflectDateRange_WhenEndDateComparedToStartDate()
    {
        // Arrange
        var singleDay = SeasonTournamentViewModelFactory.Create(
            startDate: NebaTime.Today(TimeProvider.System).AddDays(5),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(5));
        var multiDay = SeasonTournamentViewModelFactory.Create(
            startDate: NebaTime.Today(TimeProvider.System).AddDays(5),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(7));

        // Assert
        singleDay.IsMultiDay.ShouldBeFalse();
        multiDay.IsMultiDay.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should choose added money over entry fee for display price")]
    public void DisplayPrice_ShouldPreferAddedMoney_WhenAddedMoneyIsPositive()
    {
        // Arrange
        var model = SeasonTournamentViewModelFactory.Create() with
        {
            AddedMoney = 1200m,
            EntryFee = 95m,
        };

        // Assert
        model.HasAddedMoney.ShouldBeTrue();
        model.DisplayPriceLabel.ShouldBe("Added money");
        model.DisplayPrice.ShouldBe(1200m);
    }

    [Fact(DisplayName = "Should fall back to entry fee when added money is not positive")]
    public void DisplayPrice_ShouldUseEntryFee_WhenAddedMoneyIsZeroOrNull()
    {
        // Arrange
        var zeroAddedMoney = SeasonTournamentViewModelFactory.Create() with
        {
            AddedMoney = 0m,
            EntryFee = 110m,
        };

        // Assert
        zeroAddedMoney.HasAddedMoney.ShouldBeFalse();
        zeroAddedMoney.DisplayPriceLabel.ShouldBe("Entry fee");
        zeroAddedMoney.DisplayPrice.ShouldBe(110m);
    }

    [Fact(DisplayName = "Should report multiple money sources only when sponsor money and NEBA added money are both positive")]
    public void HasMultipleMoneySources_ShouldRequireBothSponsorAndNebaMoney_WhenEvaluated()
    {
        // Arrange
        var both = SeasonTournamentViewModelFactory.Create() with
        {
            SponsorMoney = 1000m,
            NebaAddedMoney = 500m,
        };
        var sponsorOnly = both with { NebaAddedMoney = 0m };
        var nebaOnly = both with { SponsorMoney = 0m };
        var neither = both with { SponsorMoney = 0m, NebaAddedMoney = 0m };

        // Assert
        both.HasMultipleMoneySources.ShouldBeTrue();
        sponsorOnly.HasMultipleMoneySources.ShouldBeFalse();
        nebaOnly.HasMultipleMoneySources.ShouldBeFalse();
        neither.HasMultipleMoneySources.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should report capacity data only when entries and max entries are present")]
    public void HasCapacityData_ShouldRequireBothCounts_WhenEvaluated()
    {
        // Arrange
        var fullData = SeasonTournamentViewModelFactory.Create() with
        {
            Entries = 40,
            MaxEntries = 72,
        };
        var missingEntries = fullData with { Entries = null };
        var missingMaxEntries = fullData with { MaxEntries = null };

        // Assert
        fullData.HasCapacityData.ShouldBeTrue();
        missingEntries.HasCapacityData.ShouldBeFalse();
        missingMaxEntries.HasCapacityData.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should compute host and sponsor convenience flags from nullable values")]
    public void HostAndSponsorFlags_ShouldReflectBackingValues_WhenEvaluated()
    {
        // Arrange
        var model = SeasonTournamentViewModelFactory.Create() with
        {
            BowlingCenterName = "King Pin Lanes",
            Sponsor = "Acme",
        };

        // Assert
        model.HasHost.ShouldBeTrue();
        model.HasSponsor.ShouldBeTrue();
        model.CanRegister.ShouldBeTrue();

        (model with { BowlingCenterName = null }).HasHost.ShouldBeFalse();
        (model with { Sponsor = null }).HasSponsor.ShouldBeFalse();
        (model with { RegistrationUrl = null }).CanRegister.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should expose winner convenience flag based on collection count")]
    public void HasWinners_ShouldBeTrueOnlyWhenWinnersExist_WhenEvaluated()
    {
        // Arrange
        var withWinners = SeasonTournamentViewModelFactory.Create() with
        {
            Winners = ["A Winner"],
        };
        var withoutWinners = withWinners with { Winners = [] };

        // Assert
        withWinners.HasWinners.ShouldBeTrue();
        withoutWinners.HasWinners.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should show the champion badge only when winners exist and the tournament is title eligible")]
    public void ShowChampionBadge_ShouldBeTrueOnlyWhenWinnersExistAndTitleEligible_WhenEvaluated()
    {
        // Arrange
        var eligibleWithWinners = SeasonTournamentViewModelFactory.Create() with
        {
            Winners = ["A Winner"],
            TitleEligible = true,
        };
        var ineligibleWithWinners = eligibleWithWinners with { TitleEligible = false };
        var eligibleWithoutWinners = eligibleWithWinners with { Winners = [] };

        // Assert
        eligibleWithWinners.ShowChampionBadge.ShouldBeTrue();
        ineligibleWithWinners.ShowChampionBadge.ShouldBeFalse();
        eligibleWithoutWinners.ShowChampionBadge.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should compute merged season and past flags from season and end date")]
    public void SeasonalFlags_ShouldReflectSeasonAndEndDate_WhenEvaluated()
    {
        // Arrange
        var mergedPast = SeasonTournamentViewModelFactory.Create(
            season: "2020-21",
            endDate: NebaTime.Today(TimeProvider.System).AddDays(-1));
        var currentOrFuture = SeasonTournamentViewModelFactory.Create(
            season: NebaTime.Today(TimeProvider.System).Year.ToString(System.Globalization.CultureInfo.InvariantCulture),
            endDate: NebaTime.Today(TimeProvider.System));

        // Assert
        mergedPast.IsMergedSeason.ShouldBeTrue();
        mergedPast.IsPast.ShouldBeTrue();

        currentOrFuture.IsMergedSeason.ShouldBeFalse();
        currentOrFuture.IsPast.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should compute days until start with zero floor and urgent window")]
    public void StartDateConvenience_ShouldApplyZeroFloorAndUrgencyWindow_WhenEvaluated()
    {
        // Arrange
        var today = SeasonTournamentViewModelFactory.Create(
            startDate: NebaTime.Today(TimeProvider.System),
            endDate: NebaTime.Today(TimeProvider.System));
        var in21Days = SeasonTournamentViewModelFactory.Create(
            startDate: NebaTime.Today(TimeProvider.System).AddDays(21),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(21));
        var in22Days = SeasonTournamentViewModelFactory.Create(
            startDate: NebaTime.Today(TimeProvider.System).AddDays(22),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(22));
        var yesterday = SeasonTournamentViewModelFactory.Create(
            startDate: NebaTime.Today(TimeProvider.System).AddDays(-1),
            endDate: NebaTime.Today(TimeProvider.System).AddDays(-1));

        // Assert
        today.DaysUntilStart.ShouldBe(0);
        today.IsUrgent.ShouldBeTrue();

        in21Days.IsUrgent.ShouldBeTrue();
        in22Days.IsUrgent.ShouldBeFalse();

        yesterday.DaysUntilStart.ShouldBe(0);
        yesterday.IsUrgent.ShouldBeFalse();
    }

    [Theory(DisplayName = "Should word the urgency countdown for singular and plural days")]
    [InlineData(0, "Today", "Starts today")]
    [InlineData(1, "Tomorrow", "Starts tomorrow")]
    [InlineData(2, "In 2 days", "Starts in 2 days")]
    [InlineData(21, "In 21 days", "Starts in 21 days")]
    public void UrgencyLabels_ShouldReadNaturally_ForDaysUntilStart(int days, string label, string ariaLabel)
    {
        // Arrange
        var start = NebaTime.Today(TimeProvider.System).AddDays(days);
        var tournament = SeasonTournamentViewModelFactory.Create(startDate: start, endDate: start);

        // Act
        var actualLabel = tournament.UrgencyLabel;
        var actualAriaLabel = tournament.UrgencyAriaLabel;

        // Assert
        actualLabel.ShouldBe(label);
        actualAriaLabel.ShouldBe(ariaLabel);
    }

    [Fact(DisplayName = "Should build location text from host and city combinations")]
    public void DisplayLocation_ShouldReturnExpectedText_WhenHostAndCityVary()
    {
        // Arrange
        var fullLocation = SeasonTournamentViewModelFactory.Create() with
        {
            BowlingCenterName = "North Bowl",
            BowlingCenterCity = "Lynn",
        };
        var hostOnly = fullLocation with { BowlingCenterCity = null };
        var missingHost = fullLocation with { BowlingCenterName = null };

        // Assert
        fullLocation.DisplayLocation.ShouldBe("North Bowl · Lynn");
        hostOnly.DisplayLocation.ShouldBe("North Bowl");
        missingHost.DisplayLocation.ShouldBeNull();
    }

    [Fact(DisplayName = "Should format date range for single day and multi month spans")]
    public void FormatDateRange_ShouldHandleSingleAndMultiMonthSpans_WhenCalled()
    {
        // Arrange
        var singleDay = SeasonTournamentViewModelFactory.Create(
            startDate: new DateOnly(2026, 4, 10),
            endDate: new DateOnly(2026, 4, 10));
        var sameMonth = SeasonTournamentViewModelFactory.Create(
            startDate: new DateOnly(2026, 4, 10),
            endDate: new DateOnly(2026, 4, 12));
        var acrossMonths = SeasonTournamentViewModelFactory.Create(
            startDate: new DateOnly(2026, 4, 30),
            endDate: new DateOnly(2026, 5, 2));

        // Assert
        singleDay.FormatDateRange().ShouldBe("Apr 10, 2026");
        sameMonth.FormatDateRange().ShouldBe("Apr 10–12, 2026");
        acrossMonths.FormatDateRange().ShouldBe("Apr 30 – May 2, 2026");
    }

    [Fact(DisplayName = "Should return pattern display with name and length when both exist")]
    public void PatternDisplay_ShouldPreferNameAndLength_WhenLengthExists()
    {
        // Arrange
        var model = SeasonTournamentViewModelFactory.Create() with
        {
            PatternName = "Scorpion",
            PatternLength = 42,
            PatternLengthCategory = "Medium",
        };

        // Assert
        model.PatternDisplay.ShouldBe("Scorpion · 42 ft");
    }

    [Fact(DisplayName = "Should fall back to pattern length category when name or length is missing")]
    public void PatternDisplay_ShouldFallbackToCategory_WhenNameOrLengthMissing()
    {
        // Arrange
        var missingLength = SeasonTournamentViewModelFactory.Create() with
        {
            PatternName = "Scorpion",
            PatternLength = null,
            PatternLengthCategory = "Medium",
        };

        var missingName = SeasonTournamentViewModelFactory.Create() with
        {
            PatternName = null,
            PatternLength = 42,
            PatternLengthCategory = "Long",
        };

        // Assert
        missingLength.PatternDisplay.ShouldBe("Medium");
        missingName.PatternDisplay.ShouldBe("Long");
    }

    [Theory(DisplayName = "ShowDefendingChampions is true only for a scheduled tournament that has defending teams")]
    [InlineData("Scheduled", true, true, TestDisplayName = "Scheduled with teams")]
    [InlineData("Scheduled", false, false, TestDisplayName = "Scheduled without teams")]
    [InlineData("Completed", true, false, TestDisplayName = "Completed")]
    [InlineData("Truncated", true, false, TestDisplayName = "Truncated")]
    [InlineData("Cancelled", true, false, TestDisplayName = "Cancelled")]
    public void ShowDefendingChampions_ShouldRequireScheduledAndTeams(string status, bool hasTeams, bool expected)
    {
        // Arrange
        var model = Neba.TestFactory.Tournaments.SeasonTournamentViewModelFactory.Create(
            status: status,
            defendingChampions: hasTeams ? [Neba.TestFactory.Tournaments.DefendingTeamViewModelFactory.Create()] : []);

        // Act & Assert
        model.ShowDefendingChampions.ShouldBe(expected);
    }

    [Theory(DisplayName = "ShowTeamEligibilityLink is true only for a scheduled team event")]
    [InlineData("Scheduled", 2, true, TestDisplayName = "Scheduled doubles")]
    [InlineData("Scheduled", 5, true, TestDisplayName = "Scheduled baker")]
    [InlineData("Scheduled", 1, false, TestDisplayName = "Scheduled singles")]
    [InlineData("Completed", 2, false, TestDisplayName = "Completed doubles")]
    [InlineData("Cancelled", 2, false, TestDisplayName = "Cancelled doubles")]
    public void ShowTeamEligibilityLink_ShouldRequireScheduledTeamEvent(string status, int teamSize, bool expected)
    {
        // Arrange
        var model = Neba.TestFactory.Tournaments.SeasonTournamentViewModelFactory.Create(status: status, teamSize: teamSize);

        // Act & Assert
        model.ShowTeamEligibilityLink.ShouldBe(expected);
    }

    [Fact(DisplayName = "Should judge past and countdown by the Eastern date")]
    public void DateProperties_ShouldUseEasternDate_WhenUtcIsAlreadyTomorrow()
    {
        // Arrange
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero));
        var endsToday = SeasonTournamentViewModelFactory.Create(
            startDate: new DateOnly(2026, 12, 31),
            endDate: new DateOnly(2026, 12, 31)) with
        { Clock = clock };
        var startsTomorrow = SeasonTournamentViewModelFactory.Create(
            startDate: new DateOnly(2027, 1, 1),
            endDate: new DateOnly(2027, 1, 1)) with
        { Clock = clock };

        // Act
        var isPast = endsToday.IsPast;
        var label = startsTomorrow.UrgencyLabel;

        // Assert
        isPast.ShouldBeFalse();
        label.ShouldBe("Tomorrow");
        startsTomorrow.DaysUntilStart.ShouldBe(1);
    }
}