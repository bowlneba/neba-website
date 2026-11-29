using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesFinaleOrderTests
{
    // The finalists, last Series Position first.
    private static List<BowlerId> Reversed(AdvancementHarness harness)
        => [.. harness.Series.Positions.Where(p => p.IsFinalist == true).OrderByDescending(p => p.Position).Select(p => p.BowlerId)];

    private static ErrorOr<AdvanceResult> Set(AdvancementHarness harness, IReadOnlyList<BowlerId> order, int? version = null, bool confirm = false)
        => harness.Series.SetFinaleOrder(order, confirm ? OfficialReset.Confirmed : OfficialReset.Refuse, version ?? harness.Series.Version);

    private static IEnumerable<BowlerId> StoredOrder(AdvancementHarness harness)
        => harness.Series.Positions.Where(p => p.FinalePosition != null).OrderBy(p => p.FinalePosition).Select(p => p.BowlerId);

    [Fact(DisplayName = "SetFinaleOrder should set finale positions 1 to N and change no payout")]
    public void SetFinaleOrder_ShouldSetPositions()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        var order = Reversed(harness);

        // Act
        var result = Set(harness, order);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ComputedNothing.ShouldBeTrue();
        result.Value.PayoutsOrStandingsChanged.ShouldBeFalse();
        StoredOrder(harness).ShouldBe(order);
        harness.Series.Payouts.Count.ShouldBe(4);
    }

    [Fact(DisplayName = "SetFinaleOrder should do nothing for the order already entered, even with a stale Version")]
    public void SetFinaleOrder_ShouldDoNothing_WhenSame()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        var order = Reversed(harness);
        Set(harness, order).IsError.ShouldBeFalse();

        // Act
        var result = Set(harness, order, version: 0);

        // Assert
        result.Value.Changed.ShouldBeFalse();
    }

    [Fact(DisplayName = "SetFinaleOrder should refuse a list that is not exactly the current finalists")]
    public void SetFinaleOrder_ShouldRefuseWrongList()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        var order = Reversed(harness);
        var outside = harness.Series.Positions.First(p => p.IsFinalist == false).BowlerId;

        // Act
        var empty = Set(harness, []);
        var shortList = Set(harness, [.. order.Skip(1)]);
        var wrong = Set(harness, [outside, .. order.Skip(1)]);
        var unknown = Set(harness, [BowlerId.New(), .. order.Skip(1)]);

        // Assert
        empty.FirstError.ShouldBe(SeriesPayoutErrors.NotCurrentFinalists);
        shortList.FirstError.ShouldBe(SeriesPayoutErrors.NotCurrentFinalists);
        wrong.FirstError.ShouldBe(SeriesPayoutErrors.NotCurrentFinalists);
        unknown.FirstError.ShouldBe(SeriesPayoutErrors.BowlerNotPositioned);
        StoredOrder(harness).ShouldBeEmpty();
    }

    [Fact(DisplayName = "SetFinaleOrder should refuse a stale Version and a Placement Round that is not Official")]
    public void SetFinaleOrder_ShouldRefuseStaleAndUnofficial()
    {
        // Arrange
        var paid = FinaleHarness.PlacementPaid();
        var computed = FinaleHarness.Computed();

        // Act
        var stale = Set(paid, Reversed(paid), version: 0);
        var unofficial = Set(computed, Reversed(computed));

        // Assert
        stale.FirstError.ShouldBe(SeriesAdvancementErrors.VersionConflict);
        unofficial.FirstError.ShouldBe(SeriesPayoutErrors.PlacementNotOfficial);
    }

    [Fact(DisplayName = "A replacement should clear an entered order")]
    public void ReplaceFinalist_ShouldClearOrder()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        var order = Reversed(harness);
        Set(harness, order).IsError.ShouldBeFalse();
        var below = harness.Series.Positions.First(p => p.IsFinalist == false).BowlerId;

        // Act
        var result = harness.Series.ReplaceFinalist(order[0], below, harness.Series.Version);

        // Assert
        result.IsError.ShouldBeFalse();
        StoredOrder(harness).ShouldBeEmpty();
    }
}