using System.Globalization;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SidePrizeFundTests
{
    private static readonly DateOnly StartDate = SidePrizeFundFactsFactory.ValidStartDate;
    private static readonly DateOnly EndDate = SidePrizeFundFactsFactory.ValidEndDate;

    private static DateOnly Date(string value) => DateOnly.Parse(value, CultureInfo.InvariantCulture);

    private static SidePrizeFundFacts Facts(BowlerId bowlerId, SidePrizeFundBowler? bowler = null, TournamentStatus? status = null,
        TournamentType? tournamentType = null)
        => SidePrizeFundFactsFactory.Create(
            tournamentType,
            status,
            bowlers: new Dictionary<BowlerId, SidePrizeFundBowler> { [bowlerId] = bowler ?? SidePrizeFundBowlerFactory.Create() });

    // The tournament runs 2026-10-03 to 2026-10-04.
    [Theory(DisplayName = "IsEligible should count maximum age on the start date and minimum age on the end date")]
    [InlineData(null, 17, "2008-10-03", false, TestDisplayName = "Under 18, birthday the day before")]
    [InlineData(null, 17, "2008-10-04", true, TestDisplayName = "Under 18, birthday that day")]
    [InlineData(50, null, "1976-10-04", true, TestDisplayName = "50 and over, turns 50 on time")]
    [InlineData(50, null, "1976-10-05", false, TestDisplayName = "50 and over, turns 50 too late")]
    public void IsEligible_ShouldApplyAgeRule(int? minimumAge, int? maximumAge, string born, bool expected)
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create(minimumAge: minimumAge, maximumAge: maximumAge, gender: minimumAge is null && maximumAge is null ? Gender.Male : null);

        // Act
        var eligible = fund.IsEligible(Gender.Male, Date(born), StartDate, EndDate);

        // Assert
        eligible.ShouldBe(expected);
    }

    [Theory(DisplayName = "IsEligible should treat a 29 February birthday as 28 February in other years")]
    [InlineData("2026-02-27", true, TestDisplayName = "Leap day, February 27")]
    [InlineData("2026-02-28", false, TestDisplayName = "Leap day, February 28")]
    public void IsEligible_ShouldHandleLeapDayBirth(string start, bool expected)
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create(maximumAge: 17);

        // Act
        var eligible = fund.IsEligible(Gender.Female, new DateOnly(2008, 2, 29), Date(start), Date(start));

        // Assert
        eligible.ShouldBe(expected);
    }

    [Theory(DisplayName = "IsEligible should leave a bowler with a missing record undecided unless another rule shuts them out")]
    [InlineData("F", "2011-03-01", true, TestDisplayName = "Woman, youth")]
    [InlineData("M", "2011-03-01", false, TestDisplayName = "Man, youth")]
    [InlineData("M", null, false, TestDisplayName = "Man, no birth date")]
    [InlineData("F", null, null, TestDisplayName = "Woman, no birth date")]
    [InlineData(null, "2011-03-01", null, TestDisplayName = "No gender, youth")]
    [InlineData(null, "1980-03-01", false, TestDisplayName = "No gender, adult")]
    public void IsEligible_ShouldCombineRules(string? gender, string? born, bool? expected)
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create(maximumAge: 17, gender: Gender.Female);

        // Act
        var eligible = fund.IsEligible(
            gender is null ? null : Gender.FromValue(gender), born is null ? null : Date(born), StartDate, EndDate);

        // Assert
        eligible.ShouldBe(expected);
    }

    [Fact(DisplayName = "Create should refuse a team tournament")]
    public void Create_ShouldReturnError_WhenTeamEvent()
    {
        // Arrange
        var definition = SidePrizeFundDefinitionFactory.Create();

        // Act
        var result = SidePrizeFund.Create(TournamentId.New(), TournamentType.Doubles, definition);

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.SinglesOnly);
    }

    public static TheoryData<string, SidePrizeFundDefinition> RefusedDefinitions()
    {
        var sponsor = SponsorId.New();
        var valid = SidePrizeFundDefinitionFactory.Create();
        var paying = SidePrizeFundPlaceDefinitionFactory.Paying;

        return new()
        {
            { "SidePrizeFund.NameInvalid", valid with { Name = "  " } },
            { "SidePrizeFund.NameInvalid", valid with { Name = new string('a', SidePrizeFund.MaximumNameLength + 1) } },
            { "SidePrizeFund.RuleRequired", valid with { MaximumAge = null } },
            { "SidePrizeFund.AgeRangeInvalid", valid with { MaximumAge = 0 } },
            { "SidePrizeFund.AgeRangeInvalid", valid with { MinimumAge = 30, MaximumAge = 20 } },
            { "SidePrizeFund.AgeRangeInvalid", valid with { MaximumAge = SidePrizeFund.MaximumAllowedAge + 1 } },
            { "SidePrizeFund.AgeRangeInvalid", valid with { MinimumAge = SidePrizeFund.MaximumAllowedAge + 1, MaximumAge = null } },
            {
                "SidePrizeFund.DuplicateSponsor",
                valid with
                {
                    Contributions = [SidePrizeFundContributionDefinitionFactory.Create(sponsor), SidePrizeFundContributionDefinitionFactory.Create(sponsor)]
                }
            },
            { "SidePrizeFund.AmountInvalid", valid with { NebaMoney = -1m } },
            { "SidePrizeFund.AmountInvalid", valid with { Places = paying(100_000m) } },
            { "SidePrizeFund.AmountInvalid", valid with { Places = paying(100m, 0m) } },
            { "SidePrizeFund.AmountInvalid", valid with { Contributions = [SidePrizeFundContributionDefinitionFactory.Create(amount: 0m)] } },
            { "SidePrizeFund.PlacesNotConsecutive", valid with { Places = [SidePrizeFundPlaceDefinitionFactory.Create(2)] } },
            { "SidePrizeFund.PlacesMustEqualMoney", valid with { Places = paying(99.99m) } },
            { "SidePrizeFund.PlacesMustEqualMoney", valid with { Places = paying(100.01m) } },
            { "SidePrizeFund.PlacesMustEqualMoney", valid with { NebaMoney = 0m, Contributions = [], Places = paying(10m) } }
        };
    }

    [Theory(DisplayName = "Create should refuse a definition that breaks a rule")]
    [MemberData(nameof(RefusedDefinitions), DisableDiscoveryEnumeration = true)]
    public void Create_ShouldReturnError_WhenDefinitionBreaksRule(string code, SidePrizeFundDefinition definition)
    {
        // Arrange

        // Act
        var result = SidePrizeFund.Create(TournamentId.New(), TournamentType.Singles, definition);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "Create should accept places that equal the money to the cent")]
    public void Create_ShouldSucceed_WhenPlacesEqualMoney()
    {
        // Arrange
        var definition = SidePrizeFundDefinitionFactory.Create(
            name: " Youth ",
            nebaMoney: 0.50m,
            contributions: [SidePrizeFundContributionDefinitionFactory.Create(amount: 100.25m)],
            places: SidePrizeFundPlaceDefinitionFactory.Paying(60.75m, 40m));

        // Act
        var result = SidePrizeFund.Create(TournamentId.New(), TournamentType.Singles, definition);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Name.ShouldBe("Youth");
        result.Value.Total.ShouldBe(100.75m);
    }

    [Theory(DisplayName = "Create should accept money with no places yet")]
    [InlineData(0, 100, TestDisplayName = "Sponsor money only")]
    [InlineData(100, 0, TestDisplayName = "NEBA money only")]
    [InlineData(0, 0, TestDisplayName = "No money at all")]
    public void Create_ShouldSucceed_WhenThereAreNoPlaces(int nebaMoney, int sponsorMoney)
    {
        // Arrange
        var definition = SidePrizeFundDefinitionFactory.Create(
            nebaMoney: nebaMoney,
            contributions: sponsorMoney > 0 ? [SidePrizeFundContributionDefinitionFactory.Create(amount: sponsorMoney)] : [],
            places: []);

        // Act
        var result = SidePrizeFund.Create(TournamentId.New(), TournamentType.Singles, definition);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Places.ShouldBeEmpty();
        result.Value.Total.ShouldBe(nebaMoney + sponsorMoney);
    }

    [Fact(DisplayName = "Update should refuse places that do not match the money once any are added")]
    public void Update_ShouldReturnError_WhenPlacesAddedThatDoNotMatchMoney()
    {
        // Arrange
        var fund = SidePrizeFund.Create(
            TournamentId.New(), TournamentType.Singles,
            SidePrizeFundDefinitionFactory.Create(nebaMoney: 100m, contributions: [], places: [])).Value;

        // Act
        var result = fund.Update(SidePrizeFundDefinitionFactory.Create(
            nebaMoney: 100m, contributions: [], places: SidePrizeFundPlaceDefinitionFactory.Paying(60m)));

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.PlacesMustEqualMoney);
        fund.Places.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Update should keep the ids of lines and places that stay")]
    public void Update_ShouldKeepIds()
    {
        // Arrange
        var sponsor = SponsorId.New();
        var fund = SidePrizeFundFactory.Create(contributions: [SidePrizeFundContributionDefinitionFactory.Create(sponsor, 100m)]);
        var lineId = fund.Contributions.Single().Id;
        var placeId = fund.Places.Single().Id;

        // Act
        var result = fund.Update(SidePrizeFundDefinitionFactory.Create(
            contributions: [SidePrizeFundContributionDefinitionFactory.Create(sponsor, 150m)],
            places: SidePrizeFundPlaceDefinitionFactory.Paying(100m, 50m)));

        // Assert
        result.IsError.ShouldBeFalse();
        fund.Contributions.Single().Id.ShouldBe(lineId);
        fund.Places.Single(p => p.Place == 1).Id.ShouldBe(placeId);
        fund.Total.ShouldBe(150m);
    }

    [Fact(DisplayName = "Update should change nothing when it is refused")]
    public void Update_ShouldKeepFund_WhenRefused()
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create();

        // Act
        var result = fund.Update(SidePrizeFundDefinitionFactory.Create(name: "Other", places: SidePrizeFundPlaceDefinitionFactory.Paying(50m)));

        // Assert
        result.IsError.ShouldBeTrue();
        fund.Name.ShouldBe(SidePrizeFundDefinitionFactory.ValidName);
        fund.Places.Count.ShouldBe(1);
    }

    public static TheoryData<string, SidePrizeFundWinnerDefinition, SidePrizeFundBowler> RefusedWinners()
    {
        var winner = SidePrizeFundWinnerDefinitionFactory.Create();
        var youth = SidePrizeFundBowlerFactory.Create();

        return new()
        {
            { "SidePrizeFund.NotEligible", winner, youth with { DateOfBirth = new DateOnly(1980, 1, 1) } },
            { "SidePrizeFund.NotEligible", winner, youth with { DateOfBirth = null } },
            { "SidePrizeFund.PlaceInvalid", winner with { Place = 0 }, youth },
            { "SidePrizeFund.AmountInvalid", winner with { Amount = 0m }, youth },
            { "SidePrizeFund.AmountInvalid", winner with { Amount = 100_000m }, youth },
            // 18 before the year starts, and still young enough under a rule that reaches 30.
            { "TournamentResult.Scholarship.NotAllowed", winner with { IsScholarship = true }, youth with { DateOfBirth = new DateOnly(2000, 1, 1) } }
        };
    }

    [Theory(DisplayName = "ReplaceWinners should refuse a winner that breaks a rule")]
    [MemberData(nameof(RefusedWinners), DisableDiscoveryEnumeration = true)]
    internal void ReplaceWinners_ShouldReturnError_WhenWinnerBreaksRule(
        string code, SidePrizeFundWinnerDefinition winner, SidePrizeFundBowler bowler)
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create(maximumAge: code.StartsWith("TournamentResult", StringComparison.Ordinal) ? 30 : 17);

        // Act
        var result = fund.ReplaceWinners([winner], Facts(winner.BowlerId, bowler));

        // Assert
        result.FirstError.Code.ShouldBe(code);
        fund.Winners.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ReplaceWinners should refuse a bowler with no result")]
    public void ReplaceWinners_ShouldReturnError_WhenBowlerHasNoResult()
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create();

        // Act
        var result = fund.ReplaceWinners([SidePrizeFundWinnerDefinitionFactory.Create()], SidePrizeFundFactsFactory.Create());

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.NotInTournament);
    }

    [Fact(DisplayName = "ReplaceWinners should refuse the same bowler twice")]
    public void ReplaceWinners_ShouldReturnError_WhenBowlerRepeats()
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create();
        var winner = SidePrizeFundWinnerDefinitionFactory.Create();

        // Act
        var result = fund.ReplaceWinners([winner, winner], Facts(winner.BowlerId));

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.DuplicateWinner);
    }

    [Fact(DisplayName = "ReplaceWinners should refuse a tournament that is not finished")]
    public void ReplaceWinners_ShouldReturnError_WhenNotOpen()
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create();
        var winner = SidePrizeFundWinnerDefinitionFactory.Create();

        // Act
        var result = fund.ReplaceWinners([winner], Facts(winner.BowlerId, status: TournamentStatus.Cancelled));

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.NotOpen);
    }

    [Fact(DisplayName = "ReplaceWinners should refuse a team tournament")]
    public void ReplaceWinners_ShouldReturnError_WhenTeamEvent()
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create();
        var winner = SidePrizeFundWinnerDefinitionFactory.Create();

        // Act
        var result = fund.ReplaceWinners([winner], Facts(winner.BowlerId, tournamentType: TournamentType.Doubles));

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.SinglesOnly);
    }

    [Theory(DisplayName = "ReplaceWinners should raise the cash event only when the cash changes")]
    [InlineData(1, 100, false, false, TestDisplayName = "First place at the total")]
    [InlineData(2, 100, false, false, TestDisplayName = "Second place alone")]
    [InlineData(1, 101, false, true, TestDisplayName = "Places over the total")]
    [InlineData(1, 100, true, true, TestDisplayName = "Places over with a scholarship")]
    public void ReplaceWinners_ShouldRaiseEvent_OnlyWhenCashChanges(int place, int amount, bool scholarship, bool raises)
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create();
        var winner = SidePrizeFundWinnerDefinitionFactory.Create();
        var facts = Facts(winner.BowlerId);
        fund.ReplaceWinners([winner], facts);
        var winnerId = fund.Winners.Single().Id;
        fund.ClearDomainEvents();

        // Act
        var result = fund.ReplaceWinners([winner with { Place = place, Amount = amount, IsScholarship = scholarship }], facts);

        // Assert
        result.IsError.ShouldBeFalse();
        fund.DomainEvents.OfType<SidePrizeCashChanged>().Any().ShouldBe(raises);
        var saved = fund.Winners.ShouldHaveSingleItem();
        saved.Id.ShouldBe(winnerId);
        saved.Place.ShouldBe(place);
        saved.Amount.ShouldBe(amount);
        saved.IsScholarship.ShouldBe(scholarship);
    }

    [Theory(DisplayName = "PrepareRemoval should raise the cash event only when the fund has winners")]
    [InlineData(true, TestDisplayName = "Scholarship allowed")]
    [InlineData(false, TestDisplayName = "Scholarship not allowed")]
    public void PrepareRemoval_ShouldRaiseEvent_WhenWinnersExist(bool hasWinners)
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create();
        var winner = SidePrizeFundWinnerDefinitionFactory.Create();
        if (hasWinners)
        {
            fund.ReplaceWinners([winner], Facts(winner.BowlerId));
            fund.ClearDomainEvents();
        }

        // Act
        fund.PrepareRemoval();

        // Assert
        fund.DomainEvents.OfType<SidePrizeCashChanged>().Any().ShouldBe(hasWinners);
    }
}