using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentPrizeListTests
{
    private static readonly DateTimeOffset Now = TournamentPrizeListFactory.ValidSavedAtUtc;
    private static readonly BowlerId Alex = BowlerId.New();
    private static readonly BowlerId Blair = BowlerId.New();
    private static readonly HashSet<BowlerId> Both = [Alex, Blair];

    [Theory(DisplayName = "Share should round each winner's share up to a whole dollar")]
    [InlineData(51, 10, 6)]
    [InlineData(50, 2, 25)]
    [InlineData(50.50, 1, 51)]
    public void Share_ShouldRoundUp(decimal total, int winners, decimal expected)
    {
        // Arrange
        // Act
        var share = TournamentPrizeList.Share(total, winners);

        // Assert
        share.ShouldBe(expected);
    }

    [Theory(DisplayName = "IsOpen should need a finished tournament with results")]
    [InlineData("Completed", true, true)]
    [InlineData("Truncated", true, true)]
    [InlineData("Completed", false, false)]
    [InlineData("Scheduled", true, false)]
    [InlineData("Cancelled", true, false)]
    public void IsOpen_ShouldNeedResults(string status, bool recorded, bool expected)
    {
        // Arrange
        DateTimeOffset? recordedAt = recorded ? Now : null;

        // Act
        var open = TournamentPrizeList.IsOpen(TournamentStatus.FromName(status), recordedAt);

        // Assert
        open.ShouldBe(expected);
    }

    [Fact(DisplayName = "ReplaceSidePrizes should split the high side cut total, rounded up")]
    public void ReplaceSidePrizes_ShouldSplitHighSideCut()
    {
        // Arrange
        var list = TournamentPrizeListFactory.Create();
        var facts = SidePrizeFactsFactory.Create(bowlerIds: Both);

        // Act
        var result = list.ReplaceSidePrizes(
            [SidePrizeDefinitionFactory.HighSideCut(Alex), SidePrizeDefinitionFactory.HighSideCut(Blair)], 51m, facts, Now);

        // Assert
        result.IsError.ShouldBeFalse();
        list.SidePrizes.Select(p => p.Amount).ShouldBe([26m, 26m]);
        list.HighSideCutTotal.ShouldBe(51m);
        list.SavedAtUtc.ShouldBe(Now);
    }

    [Fact(DisplayName = "ReplaceSidePrizes should need a total when the high side cut has a winner")]
    public void ReplaceSidePrizes_ShouldNeedHighSideCutTotal()
    {
        // Arrange
        var list = TournamentPrizeListFactory.Create();
        var facts = SidePrizeFactsFactory.Create(bowlerIds: Both);

        // Act
        var result = list.ReplaceSidePrizes([SidePrizeDefinitionFactory.HighSideCut(Alex)], null, facts, Now);

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.AmountRequired);
    }

    [Fact(DisplayName = "ReplaceSidePrizes should keep the id of a row that stays")]
    public void ReplaceSidePrizes_ShouldKeepIds()
    {
        // Arrange
        var list = TournamentPrizeListFactory.CreateSaved(
            [SidePrizeDefinitionFactory.Create(bowlerId: Alex, amount: 75m)]);
        var id = list.SidePrizes.Single().Id;

        // Act
        var result = list.ReplaceSidePrizes(
            [SidePrizeDefinitionFactory.Create(bowlerId: Alex, amount: 80m), SidePrizeDefinitionFactory.Ball(Blair)],
            null, SidePrizeFactsFactory.Create(bowlerIds: Both), Now);

        // Assert
        result.IsError.ShouldBeFalse();
        list.SidePrizes.Count.ShouldBe(2);
        var kept = list.SidePrizes.Single(p => p.Kind == SidePrizeKind.HighQualifier);
        kept.Id.ShouldBe(id);
        kept.Amount.ShouldBe(80m);
    }

    [Fact(DisplayName = "ReplaceSidePrizes should leave the list as it was when it refuses")]
    public void ReplaceSidePrizes_ShouldNotChange_WhenRefused()
    {
        // Arrange
        var list = TournamentPrizeListFactory.CreateSaved([SidePrizeDefinitionFactory.Create(bowlerId: Alex)]);

        // Act
        var result = list.ReplaceSidePrizes(
            [SidePrizeDefinitionFactory.Ball(Alex), SidePrizeDefinitionFactory.Create(SidePrizeKind.UnusedEntry, bowlerId: Alex)],
            null, SidePrizeFactsFactory.Create(bowlerIds: Both), Now.AddDays(1));

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.UnusedEntryOnlyAtChampions);
        list.SidePrizes.Single().Kind.ShouldBe(SidePrizeKind.HighQualifier);
        list.SavedAtUtc.ShouldBe(Now);
    }

    [Fact(DisplayName = "ReplaceSidePrizes should refuse a tournament without results")]
    public void ReplaceSidePrizes_ShouldRefuse_WhenNotOpen()
    {
        // Arrange
        var facts = SidePrizeFactsFactory.Create(status: TournamentStatus.Scheduled);

        // Act
        var result = TournamentPrizeListFactory.Create().ReplaceSidePrizes([], null, facts, Now);

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.NotOpen);
    }

    public static TheoryData<string, string, string> Refusals => new()
    {
        { "Singles", "duplicate", "TournamentPrizeList.Duplicate" },
        { "Singles", "twoQualifiers", "TournamentPrizeList.TooManyHighQualifiers" },
        { "Singles", "stranger", "TournamentPrizeList.NotInTournament" },
        { "Doubles", "sideCut", "TournamentPrizeList.NoSideCutsInTeamEvents" },
        { "Trios", "ball", "TournamentPrizeList.NoBalls" },
        { "Doubles", "raffle", "TournamentPrizeList.NoRaffleInDoubles" },
        { "Singles", "titleCashNotFirst", "TournamentPrizeList.TitleCashNeedsTitle" },
        { "Tournament of Champions", "noHolder", "TournamentPrizeList.NoUnusedEntry" }
    };

    [Theory(DisplayName = "ReplaceSidePrizes should refuse what the format does not allow")]
    [MemberData(nameof(Refusals))]
    public void ReplaceSidePrizes_ShouldRefuse(string type, string scenario, string code)
    {
        // Arrange
        IReadOnlyCollection<SidePrizeDefinition> prizes = scenario switch
        {
            "duplicate" => [SidePrizeDefinitionFactory.Ball(Alex), SidePrizeDefinitionFactory.Ball(Alex)],
            "twoQualifiers" =>
            [
                SidePrizeDefinitionFactory.Create(bowlerId: Alex), SidePrizeDefinitionFactory.Create(bowlerId: Blair)
            ],
            "stranger" => [SidePrizeDefinitionFactory.Ball(BowlerId.New())],
            "sideCut" => [SidePrizeDefinitionFactory.HighSideCut(Alex)],
            "ball" => [SidePrizeDefinitionFactory.Ball(Alex)],
            "raffle" => [SidePrizeDefinitionFactory.Ball(Alex, BallPrizeReason.Raffle)],
            "titleCashNotFirst" =>
                [SidePrizeDefinitionFactory.Create(SidePrizeKind.TitleEntryCash, bowlerId: Blair)],
            _ => [SidePrizeDefinitionFactory.Create(SidePrizeKind.UnusedEntry, bowlerId: Alex)]
        };
        var facts = SidePrizeFactsFactory.Create(
            TournamentType.FromName(type), bowlerIds: Both, firstPlaceIds: new HashSet<BowlerId> { Alex });

        // Act
        var result = TournamentPrizeListFactory.Create().ReplaceSidePrizes(prizes, 50m, facts, Now);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "An unused entry holder need not have bowled")]
    public void ReplaceSidePrizes_ShouldAllowUnusedEntryHolder()
    {
        // Arrange
        var facts = SidePrizeFactsFactory.Create(
            TournamentType.TournamentOfChampions, unusedEntryHolderIds: new HashSet<BowlerId> { Alex });

        // Act
        var result = TournamentPrizeListFactory.Create().ReplaceSidePrizes(
            [SidePrizeDefinitionFactory.Create(SidePrizeKind.UnusedEntry, bowlerId: Alex)], null, facts, Now);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Theory(DisplayName = "SMART needs a bowler under 18 on January 1")]
    [InlineData(2010, false)]
    [InlineData(1990, true)]
    public void ReplaceSidePrizes_ShouldCheckScholarshipAge(int birthYear, bool refused)
    {
        // Arrange
        var facts = SidePrizeFactsFactory.Create(
            bowlerIds: Both,
            datesOfBirth: new Dictionary<BowlerId, DateOnly?> { [Alex] = new DateOnly(birthYear, 6, 1) });

        // Act
        var result = TournamentPrizeListFactory.Create().ReplaceSidePrizes(
            [SidePrizeDefinitionFactory.HighSideCut(Alex, isScholarship: true)], 50m, facts, Now);

        // Assert
        result.IsError.ShouldBe(refused);
    }

    [Theory(DisplayName = "ReplaceSidePrizes should raise SidePrizeCashChanged only when counted cash changes")]
    [InlineData("HighSideCut", true, TestDisplayName = "Counted cash added")]
    [InlineData("HighQualifier", false, TestDisplayName = "Cash a result holds")]
    [InlineData("Ball", false, TestDisplayName = "No money")]
    public void ReplaceSidePrizes_ShouldRaiseEvent_WhenCountedCashChanges(string kind, bool raises)
    {
        // Arrange
        var list = TournamentPrizeListFactory.Create();
        var definition = SidePrizeDefinitionFactory.Create(SidePrizeKind.FromName(kind), bowlerId: Alex);

        // Act
        var result = list.ReplaceSidePrizes([definition], 50m, SidePrizeFactsFactory.Create(bowlerIds: Both), Now);

        // Assert
        result.IsError.ShouldBeFalse();
        list.DomainEvents.OfType<SidePrizeCashChanged>().Any().ShouldBe(raises);
    }

    [Fact(DisplayName = "Saving the same side cash again should raise nothing")]
    public void ReplaceSidePrizes_ShouldNotRaise_WhenUnchanged()
    {
        // Arrange
        var list = TournamentPrizeListFactory.CreateSaved(
            [SidePrizeDefinitionFactory.HighSideCut(Alex)], highSideCutTotal: 50m);
        list.ClearDomainEvents();

        // Act
        list.ReplaceSidePrizes(
            [SidePrizeDefinitionFactory.HighSideCut(Alex)], 50m, SidePrizeFactsFactory.Create(bowlerIds: Both), Now);

        // Assert
        list.DomainEvents.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ReplaceSidePrizes should refuse a high side cut share that rounds up past the largest amount")]
    public void ReplaceSidePrizes_ShouldRefuseAShareTooLarge()
    {
        // Arrange
        var list = TournamentPrizeListFactory.Create();
        var facts = SidePrizeFactsFactory.Create(bowlerIds: Both);

        // Act
        var result = list.ReplaceSidePrizes([SidePrizeDefinitionFactory.HighSideCut(Alex)], 9999.50m, facts, Now);

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.ShareTooLarge);
        list.SidePrizes.ShouldBeEmpty();
    }
}