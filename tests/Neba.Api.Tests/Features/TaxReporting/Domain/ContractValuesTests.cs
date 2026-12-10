using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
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
}
