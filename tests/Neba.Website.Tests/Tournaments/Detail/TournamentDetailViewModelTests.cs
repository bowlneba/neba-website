using Microsoft.Extensions.Time.Testing;

using Neba.ServiceDefaults.Time;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Website.Tests.Tournaments.Detail;

[UnitTest]
[Component("Website.Tournaments.Detail.TournamentDetailViewModel")]
public sealed class TournamentDetailViewModelTests
{
    [Theory(DisplayName = "IsUpcoming should be false once the tournament is completed, even on its start date")]
    [InlineData(0, 0, "Completed", false)]
    [InlineData(0, 0, "Scheduled", true)]
    [InlineData(-1, 1, "Scheduled", true)]
    [InlineData(-2, -1, "Scheduled", false)]
    [InlineData(5, 6, "Scheduled", true)]
    public void IsUpcoming_ShouldReflectEndDateAndStatus(int startOffsetDays, int endOffsetDays, string status, bool expected)
    {
        // Arrange
        var today = NebaTime.Today(TimeProvider.System);
        var model = TournamentDetailViewModelFactory.Create(
            startDate: today.AddDays(startOffsetDays),
            endDate: today.AddDays(endOffsetDays),
            status: status);

        // Act
        var isUpcoming = model.IsUpcoming;

        // Assert
        isUpcoming.ShouldBe(expected);
    }

    [Fact(DisplayName = "IsUpcoming should use the Eastern date")]
    public void IsUpcoming_ShouldUseEasternDate_WhenUtcIsAlreadyTomorrow()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            startDate: new DateOnly(2026, 12, 31),
            endDate: new DateOnly(2026, 12, 31),
            status: "Scheduled") with
        { Clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero)) };

        // Act
        var isUpcoming = model.IsUpcoming;

        // Assert
        isUpcoming.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should order breakdown sponsors by amount descending")]
    public void AddedMoneyBreakdown_ShouldOrderByAmountDescending_WhenAmountsDiffer()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(sponsors:
        [
            TournamentDetailSponsorViewModelFactory.Create(name: "B", sponsorshipAmount: 700m),
            TournamentDetailSponsorViewModelFactory.Create(name: "A", sponsorshipAmount: 1000m)
        ]);

        // Act
        var lines = model.AddedMoneyBreakdown;

        // Assert
        lines.Select(l => l.Name).ShouldBe(["A", "B"]);
    }

    [Fact(DisplayName = "Should order breakdown sponsors with equal amounts alphabetically")]
    public void AddedMoneyBreakdown_ShouldOrderEqualAmountsAlphabetically_WhenAmountsTie()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(sponsors:
        [
            TournamentDetailSponsorViewModelFactory.Create(name: "Zed", sponsorshipAmount: 700m),
            TournamentDetailSponsorViewModelFactory.Create(name: "alpha", sponsorshipAmount: 700m),
            TournamentDetailSponsorViewModelFactory.Create(name: "Mid", sponsorshipAmount: 700m)
        ]);

        // Act
        var lines = model.AddedMoneyBreakdown;

        // Assert
        lines.Select(l => l.Name).ShouldBe(["alpha", "Mid", "Zed"]);
    }

    [Fact(DisplayName = "Should leave a sponsor with a zero amount out of the breakdown")]
    public void AddedMoneyBreakdown_ShouldExcludeSponsor_WhenAmountIsZero()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(sponsors:
        [
            TournamentDetailSponsorViewModelFactory.Create(name: "Presenting", sponsorshipAmount: 0m),
            TournamentDetailSponsorViewModelFactory.Create(name: "Sponsor A", sponsorshipAmount: 1000m)
        ]);

        // Act
        var lines = model.AddedMoneyBreakdown;

        // Assert
        lines.Select(l => l.Name).ShouldBe(["Sponsor A"]);
    }

    [Fact(DisplayName = "Should list NEBA last even when it contributed the most")]
    public void AddedMoneyBreakdown_ShouldListNebaLast_WhenNebaContributedTheMost()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            nebaAddedMoney: 1700m,
            sponsors:
            [
                TournamentDetailSponsorViewModelFactory.Create(name: "A", sponsorshipAmount: 1000m)
            ]);

        // Act
        var lines = model.AddedMoneyBreakdown;

        // Assert
        lines.Select(l => l.Name).ShouldBe(["A", "NEBA"]);
        lines[^1].IsNeba.ShouldBeTrue();
        lines[^1].Amount.ShouldBe(1700m);
    }

    [Fact(DisplayName = "Should omit NEBA when its added money is zero")]
    public void AddedMoneyBreakdown_ShouldOmitNeba_WhenNebaAddedMoneyIsZero()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            nebaAddedMoney: 0m,
            sponsors:
            [
                TournamentDetailSponsorViewModelFactory.Create(name: "A", sponsorshipAmount: 1000m)
            ]);

        // Act
        var lines = model.AddedMoneyBreakdown;

        // Assert
        lines.ShouldNotContain(l => l.IsNeba);
    }

    [Fact(DisplayName = "Should return an empty breakdown when no sponsor or NEBA money is attributed")]
    public void AddedMoneyBreakdown_ShouldBeEmpty_WhenNoMoneyIsAttributed()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            addedMoney: 1000m,
            nebaAddedMoney: 0m,
            sponsors: []);

        // Act
        var lines = model.AddedMoneyBreakdown;

        // Assert
        lines.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should have breakdown lines that sum to the added money total")]
    public void AddedMoneyBreakdown_ShouldSumToAddedMoney_WhenAllContributionsAreListed()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            addedMoney: 2500m,
            nebaAddedMoney: 100m,
            sponsors:
            [
                TournamentDetailSponsorViewModelFactory.Create(name: "A", sponsorshipAmount: 1000m),
                TournamentDetailSponsorViewModelFactory.Create(name: "B", sponsorshipAmount: 700m),
                TournamentDetailSponsorViewModelFactory.Create(name: "C", sponsorshipAmount: 700m)
            ]);

        // Act
        var lines = model.AddedMoneyBreakdown;

        // Assert
        lines.Sum(l => l.Amount).ShouldBe(2500m);
    }

    [Fact(DisplayName = "Should show the champion badge only when winners exist and the tournament is title eligible")]
    public void ShowChampionBadge_ShouldBeTrueOnlyWhenWinnersExistAndTitleEligible_WhenEvaluated()
    {
        // Arrange
        var eligibleWithWinners = TournamentDetailViewModelFactory.Create() with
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

    [Fact(DisplayName = "Should use the tournament's own logo URL when set")]
    public void DisplayLogoSrc_ShouldUseLogoUrl_WhenSet()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            tournamentType: "Doubles",
            logoUrl: new Uri("https://cdn.example.com/tournament-logo.png"));

        // Assert
        model.DisplayLogoSrc.ShouldBe("https://cdn.example.com/tournament-logo.png");
    }

    [Fact(DisplayName = "Should fall back to the format-specific default logo when no logo URL is set")]
    public void DisplayLogoSrc_ShouldUseFormatDefault_WhenLogoUrlIsNull()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(tournamentType: "Doubles", logoUrl: null);

        // Assert
        model.DisplayLogoSrc.ShouldBe("/images/neba-doubles.jpg");
    }

    [Theory(DisplayName = "ShowRulesLink is true only for a scheduled tournament")]
    [InlineData("Scheduled", true)]
    [InlineData("Completed", false)]
    [InlineData("Truncated", false)]
    [InlineData("Cancelled", false)]
    public void ShowRulesLink_ShouldDependOnStatus_ForInvitational(string status, bool expected)
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(tournamentType: "Invitational", status: status);

        // Assert
        model.ShowRulesLink.ShouldBe(expected);
    }

    [Fact(DisplayName = "ShowRulesLink is false for a scheduled type without a rule section")]
    public void ShowRulesLink_ShouldBeFalse_ForScheduledSenior()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(tournamentType: "Senior", status: "Scheduled");

        // Assert
        model.ShowRulesLink.ShouldBeFalse();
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
        var model = TournamentDetailViewModelFactory.Create(
            status: status,
            defendingChampions: hasTeams ? [DefendingTeamViewModelFactory.Create()] : []);

        // Act & Assert
        model.ShowDefendingChampions.ShouldBe(expected);
    }

    [Theory(DisplayName = "ShowTeamEligibilityLink is true only for a scheduled team event")]
    [InlineData("Scheduled", 2, true, TestDisplayName = "Scheduled doubles")]
    [InlineData("Scheduled", 3, true, TestDisplayName = "Scheduled trios")]
    [InlineData("Scheduled", 1, false, TestDisplayName = "Scheduled singles")]
    [InlineData("Completed", 2, false, TestDisplayName = "Completed doubles")]
    [InlineData("Truncated", 2, false, TestDisplayName = "Truncated doubles")]
    public void ShowTeamEligibilityLink_ShouldRequireScheduledTeamEvent(string status, int teamSize, bool expected)
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(status: status, teamSize: teamSize);

        // Act & Assert
        model.ShowTeamEligibilityLink.ShouldBe(expected);
    }

    [Theory(DisplayName = "ShowEligibleBowlers should be true only for a scheduled Invitational")]
    [InlineData("Invitational", "Scheduled", true, TestDisplayName = "Scheduled Invitational")]
    [InlineData("Invitational", "Completed", false, TestDisplayName = "Completed Invitational")]
    [InlineData("Invitational", "Truncated", false, TestDisplayName = "Truncated Invitational")]
    [InlineData("Invitational", "Cancelled", false, TestDisplayName = "Cancelled Invitational")]
    [InlineData("Singles", "Scheduled", false, TestDisplayName = "Scheduled Singles")]
    [InlineData("Doubles", "Scheduled", false, TestDisplayName = "Scheduled Doubles")]
    public void ShowEligibleBowlers_ShouldBeTrue_WhenScheduledInvitational(string tournamentType, string status, bool expected)
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(tournamentType: tournamentType, status: status);

        // Act
        var show = model.ShowEligibleBowlers;

        // Assert
        show.ShouldBe(expected);
    }

    [Fact(DisplayName = "ListedSponsors should add a sponsor that only funds a side prize fund")]
    public void ListedSponsors_ShouldIncludeFundOnlySponsor()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            sponsors: [TournamentDetailSponsorViewModelFactory.Create(name: "Buddies Pro Shop", slug: "buddies", sponsorshipAmount: 1500m)]) with
        {
            SidePrizeFunds =
            [
                SidePrizeFundViewModelFactory.Create(sources:
                [
                    SidePrizeFundSourceViewModelFactory.Create("Island Bowling Supply", "island", amount: 1250m)
                ])
            ]
        };

        // Act
        var listed = model.ListedSponsors;

        // Assert
        listed.Select(s => s.Slug).ShouldBe(["buddies", "island"]);
        model.HasSponsors.ShouldBeTrue();
    }

    [Fact(DisplayName = "ListedSponsors should list a sponsor once when it funds the tournament and several funds")]
    public void ListedSponsors_ShouldNotListASponsorTwice()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            sponsors: [TournamentDetailSponsorViewModelFactory.Create(name: "Buddies Pro Shop", slug: "buddies", sponsorshipAmount: 1500m)]) with
        {
            SidePrizeFunds =
            [
                SidePrizeFundViewModelFactory.Create("Youth", sources: [SidePrizeFundSourceViewModelFactory.Create("Buddies Pro Shop", "buddies", amount: 250m)]),
                SidePrizeFundViewModelFactory.Create("Senior", sources: [SidePrizeFundSourceViewModelFactory.Create("Buddies Pro Shop", "Buddies", amount: 250m)])
            ]
        };

        // Act
        var listed = model.ListedSponsors;

        // Assert
        var sponsor = listed.ShouldHaveSingleItem();
        sponsor.SponsorshipAmount.ShouldBe(2000m);
    }

    [Fact(DisplayName = "ListedSponsors should leave NEBA out of the sponsor list")]
    public void ListedSponsors_ShouldSkipNeba()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create() with
        {
            SidePrizeFunds = [SidePrizeFundViewModelFactory.Create(sources: [SidePrizeFundSourceViewModelFactory.Create("NEBA", amount: 300m)])]
        };

        // Act
        var listed = model.ListedSponsors;

        // Assert
        listed.ShouldBeEmpty();
        model.HasListedSponsors.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddedMoneyBreakdown should list a fund-only sponsor and merge a sponsor's tournament and fund money")]
    public void AddedMoneyBreakdown_ShouldIncludeFundSponsors()
    {
        // Arrange
        var model = TournamentDetailViewModelFactory.Create(
            sponsors: [TournamentDetailSponsorViewModelFactory.Create(name: "Buddies Pro Shop", slug: "buddies", sponsorshipAmount: 1500m)],
            nebaAddedMoney: 0m) with
        {
            SidePrizeFunds =
            [
                SidePrizeFundViewModelFactory.Create(sources:
                [
                    SidePrizeFundSourceViewModelFactory.Create("Island Bowling Supply", "island", amount: 1250m),
                    SidePrizeFundSourceViewModelFactory.Create("Buddies Pro Shop", "buddies", amount: 100m)
                ])
            ]
        };

        // Act
        var lines = model.AddedMoneyBreakdown;

        // Assert
        lines.Select(l => (l.Name, l.Amount)).ShouldBe([("Buddies Pro Shop", 1600m), ("Island Bowling Supply", 1250m)]);
    }
}
