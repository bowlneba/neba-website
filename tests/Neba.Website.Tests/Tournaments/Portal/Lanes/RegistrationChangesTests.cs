using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.Website.Tests.Tournaments.Portal.Lanes;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsPage")]
public sealed class RegistrationChangesTests
{
    [Fact(DisplayName = "A move to another pair should name both pairs")]
    public void Between_ShouldNameBothPairs_WhenABowlerMoves()
    {
        // Arrange
        var before = Squad(At("a", 5));
        var after = Squad(At("a", 9));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: lanes 5-6 and 9-10");
        changes.MovedIds.ShouldBe(["a"]);
    }

    [Fact(DisplayName = "A new spot on the same pair should count as a move")]
    public void Between_ShouldMarkAMove_WhenOnlyTheSpotChanges()
    {
        // Arrange
        var before = Squad(At("a", 5));
        var after = Squad(At("a", 5, "B"));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: lanes 5-6");
        changes.MovedIds.ShouldBe(["a"]);
    }

    [Fact(DisplayName = "An added bowler should name the pair, with nobody moved")]
    public void Between_ShouldNameThePair_WhenABowlerIsAdded()
    {
        // Arrange
        var before = Squad();
        var after = Squad(At("a", 5));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: lanes 5-6");
        changes.MovedIds.ShouldBe([]);
    }

    [Fact(DisplayName = "A removed bowler should name the pair, with nobody moved")]
    public void Between_ShouldNameThePair_WhenABowlerIsRemoved()
    {
        // Arrange
        var before = Squad(At("a", 5));
        var after = Squad();

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: lanes 5-6");
        changes.MovedIds.ShouldBe([]);
    }

    [Fact(DisplayName = "Paying should name the pair, with nobody moved")]
    public void Between_ShouldNameThePair_WhenABowlerPays()
    {
        // Arrange
        var before = Squad(At("a", 5, isPaid: false));
        var after = Squad(At("a", 5));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: lanes 5-6");
        changes.MovedIds.ShouldBe([]);
    }

    [Fact(DisplayName = "Being given a lane should be a move")]
    public void Between_ShouldMarkAMove_WhenABowlerIsGivenALane()
    {
        // Arrange
        var before = Squad(NoLane("a"));
        var after = Squad(At("a", 5));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: lanes 5-6, plus No lane yet");
        changes.MovedIds.ShouldBe(["a"]);
    }

    [Fact(DisplayName = "A change only among those with no lane should say so")]
    public void Between_ShouldSayNoLaneYet_WhenOnlyThatListChanges()
    {
        // Arrange
        var before = Squad();
        var after = Squad(NoLane("a"));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: No lane yet");
        changes.MovedIds.ShouldBe([]);
    }

    [Fact(DisplayName = "A change to a pair and to the No lane yet list should name both")]
    public void Between_ShouldNameBoth_WhenAPairAndTheNoLaneListChange()
    {
        // Arrange
        var before = Squad(At("a", 5, isPaid: false));
        var after = Squad(At("a", 5), NoLane("b"));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: lanes 5-6, plus No lane yet");
    }

    [Fact(DisplayName = "Four changed pairs should be counted, not named")]
    public void Between_ShouldCountThePairs_WhenFourChange()
    {
        // Arrange
        var before = Squad();
        var after = Squad(At("a", 1), At("b", 3), At("c", 5), At("d", 7));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.Text.ShouldBe("Updated: 4 pairs of lanes");
        changes.MovedIds.ShouldBe([]);
    }

    [Fact(DisplayName = "The same bowlers should give no change")]
    public void Between_ShouldGiveNothing_WhenNothingChanged()
    {
        // Arrange
        var before = Squad(At("a", 5));
        var after = Squad(At("a", 5));

        // Act
        var changes = RegistrationChanges.Between(before, after);

        // Assert
        changes.ShouldBeSameAs(RegistrationChanges.None);
    }

    private static RegistrationViewModel At(string id, int firstLane, string spot = "A", bool isPaid = true)
        => RegistrationViewModelFactory.Create(registrationId: id, isPaid: isPaid, firstLane: firstLane, spotLetter: spot);

    private static RegistrationViewModel NoLane(string id)
        => RegistrationViewModelFactory.Create(registrationId: id, hasLane: false);

    private static SquadLanesViewModel Squad(params RegistrationViewModel[] bowlers)
        => SquadLanesViewModelFactory.Create(
            pairs: [.. bowlers.Where(bowler => bowler.FirstLane is not null)
                .GroupBy(bowler => bowler.FirstLane!.Value)
                .Select(pair => LanePairViewModelFactory.Create(firstLane: pair.Key, bowlers: [.. pair]))],
            noLane: [.. bowlers.Where(bowler => bowler.FirstLane is null)]);
}