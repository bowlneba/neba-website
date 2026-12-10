using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class ContractValuesTests
{
    [Fact(DisplayName = "YearlyEarningsFilterValues should match YearlyEarningsFilter's names")]
    public void YearlyEarningsFilterValues_ShouldMatchYearlyEarningsFilterNames()
    {
        // Arrange
        string[] values =
        [
            YearlyEarningsFilterValues.All, YearlyEarningsFilterValues.AtOrOver,
            YearlyEarningsFilterValues.AtOrOverNoSsn, YearlyEarningsFilterValues.LeftOut
        ];

        // Act
        var names = YearlyEarningsFilter.List.Select(filter => filter.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "LeftOutReasonValues should match LeftOutReason's names")]
    public void LeftOutReasonValues_ShouldMatchLeftOutReasonNames()
    {
        // Arrange
        string[] values = [LeftOutReasonValues.Deceased, LeftOutReasonValues.OutsideUnitedStates];

        // Act
        var names = LeftOutReason.List.Select(reason => reason.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "ReadinessCheckKindValues should match ReadinessCheckKind's names")]
    public void ReadinessCheckKindValues_ShouldMatchReadinessCheckKindNames()
    {
        // Arrange
        string[] values =
        [
            ReadinessCheckKindValues.NoThreshold, ReadinessCheckKindValues.TournamentNotFinished,
            ReadinessCheckKindValues.ResultsNotRecorded, ReadinessCheckKindValues.SeriesWithoutPlacement,
            ReadinessCheckKindValues.SeriesPayoutNotSettled, ReadinessCheckKindValues.SeriesPlacementStale,
            ReadinessCheckKindValues.SkippedResultRows
        ];

        // Act
        var names = ReadinessCheckKind.List.Select(kind => kind.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "SkippedResultReasonValues should match SkippedResultReason's names")]
    public void SkippedResultReasonValues_ShouldMatchSkippedResultReasonNames()
    {
        // Arrange
        string[] values =
        [
            SkippedResultReasonValues.UnmappedBowler, SkippedResultReasonValues.DuplicateRows,
            SkippedResultReasonValues.CannotBePlaced, SkippedResultReasonValues.Rejected
        ];

        // Act
        var names = SkippedResultReason.List.Select(reason => reason.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "PayoutStepValues should match PayoutStep's names")]
    public void PayoutStepValues_ShouldMatchPayoutStepNames()
    {
        // Arrange
        string[] values = [PayoutStepValues.Placement, PayoutStepValues.Finale];

        // Act
        var names = Enum.GetNames<PayoutStep>();

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }
}