using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentSetOilPatternTests
{
    private static readonly DateTimeOffset RevealAt = new(2026, 10, 27, 12, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "SetOilPattern adds the pattern for qualifying and match play, with its reveal time")]
    public void SetOilPattern_ShouldAddPattern_WhenTournamentHasNone()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var oilPatternId = OilPatternId.New();

        // Act
        var result = tournament.SetOilPattern(oilPatternId, RevealAt);

        // Assert
        result.IsError.ShouldBeFalse();
        var pattern = tournament.OilPatterns.ShouldHaveSingleItem();
        pattern.OilPatternId.ShouldBe(oilPatternId);
        pattern.TournamentRounds.ShouldBe([TournamentRound.Qualifying, TournamentRound.MatchPlay]);
        tournament.OilPatternRevealDateTime.ShouldBe(RevealAt);
    }

    [Fact(DisplayName = "SetOilPattern keeps the reveal time as the same instant in UTC")]
    public void SetOilPattern_ShouldStoreUtc_WhenRevealTimeHasAnOffset()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var eastern = new DateTimeOffset(2026, 10, 27, 7, 0, 0, TimeSpan.FromHours(-5));

        // Act
        var result = tournament.SetOilPattern(OilPatternId.New(), eastern);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = tournament.OilPatternRevealDateTime.ShouldNotBeNull();
        stored.Offset.ShouldBe(TimeSpan.Zero);
        stored.ShouldBe(eastern);
    }

    [Fact(DisplayName = "SetOilPattern replaces every other pattern")]
    public void SetOilPattern_ShouldReplacePatterns_WhenTournamentHasOthers()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddOilPattern(OilPatternId.New(), TournamentRound.Qualifying);
        tournament.AddOilPattern(OilPatternId.New(), TournamentRound.MatchPlay);
        var oilPatternId = OilPatternId.New();

        // Act
        var result = tournament.SetOilPattern(oilPatternId, null);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.OilPatterns.ShouldHaveSingleItem().OilPatternId.ShouldBe(oilPatternId);
    }

    [Fact(DisplayName = "SetOilPattern gives a pattern kept from two both qualifying and match play")]
    public void SetOilPattern_ShouldCoverBothRounds_WhenKeepingOneOfTwoPatterns()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var oilPatternId = OilPatternId.New();
        tournament.AddOilPattern(OilPatternId.New(), TournamentRound.Qualifying);
        tournament.AddOilPattern(oilPatternId, TournamentRound.MatchPlay);

        // Act
        var result = tournament.SetOilPattern(oilPatternId, null);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.OilPatterns.ShouldHaveSingleItem().TournamentRounds
            .ShouldBe([TournamentRound.MatchPlay, TournamentRound.Qualifying]);
    }

    [Fact(DisplayName = "SetOilPattern keeps one entry and moves the reveal time when the pattern is set again")]
    public void SetOilPattern_ShouldKeepOneEntry_WhenSamePatternIsSetAgain()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var oilPatternId = OilPatternId.New();
        tournament.SetOilPattern(oilPatternId, RevealAt);

        // Act
        var result = tournament.SetOilPattern(oilPatternId, null);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.OilPatterns.ShouldHaveSingleItem().OilPatternId.ShouldBe(oilPatternId);
        tournament.OilPatternRevealDateTime.ShouldBeNull();
    }

    [Fact(DisplayName = "SetOilPattern drops the ticks the database cannot store from the reveal time")]
    public void SetOilPattern_ShouldTruncateRevealTimeToMicroseconds()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        tournament.SetOilPattern(OilPatternId.New(), RevealAt.AddTicks(17));

        // Assert
        tournament.OilPatternRevealDateTime.ShouldBe(RevealAt.AddTicks(10));
    }

    [Fact(DisplayName = "RemoveOilPattern clears the pattern and the reveal time")]
    public void RemoveOilPattern_ShouldClearPatternAndRevealTime()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.SetOilPattern(OilPatternId.New(), RevealAt);

        // Act
        tournament.RemoveOilPattern();

        // Assert
        tournament.OilPatterns.ShouldBeEmpty();
        tournament.OilPatternRevealDateTime.ShouldBeNull();
    }

    [Fact(DisplayName = "RemoveOilPattern does nothing when there is no pattern")]
    public void RemoveOilPattern_ShouldDoNothing_WhenThereIsNoPattern()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        tournament.RemoveOilPattern();

        // Assert
        tournament.OilPatterns.ShouldBeEmpty();
        tournament.OilPatternRevealDateTime.ShouldBeNull();
    }

    [Theory(DisplayName = "Update keeps the saved categories while a pattern is set, and takes the new ones otherwise")]
    [InlineData(true, "Short", "Sport", TestDisplayName = "Pattern set")]
    [InlineData(false, "Long", "Recreation", TestDisplayName = "No pattern")]
    public void Update_ShouldKeepSavedCategories_OnlyWhilePatternIsSet(bool hasPattern, string expectedLength, string expectedRatio)
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            patternRatioCategory: PatternRatioCategory.Sport,
            patternLengthCategory: PatternLengthCategory.ShortPattern);
        if (hasPattern)
        {
            tournament.SetOilPattern(OilPatternId.New(), RevealAt);
        }

        // Act
        var result = tournament.Update(
            name: tournament.Name,
            tournamentType: tournament.TournamentType,
            startDate: tournament.StartDate,
            endDate: tournament.EndDate,
            seasonId: tournament.SeasonId,
            statsEligible: tournament.StatsEligible,
            entryFee: tournament.EntryFee,
            nebaAddedMoney: tournament.NebaAddedMoney,
            bowlingCenterId: null,
            externalRegistrationUrl: null,
            logo: null,
            patternLengthCategory: PatternLengthCategory.LongPattern,
            patternRatioCategory: PatternRatioCategory.Recreation,
            previousTournament: null);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.PatternLengthCategory!.Name.ShouldBe(expectedLength);
        tournament.PatternRatioCategory!.Name.ShouldBe(expectedRatio);
    }
}