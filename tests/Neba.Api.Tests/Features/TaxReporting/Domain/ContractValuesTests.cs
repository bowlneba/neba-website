using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;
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
            ReadinessCheckKindValues.SkippedResultRows, ReadinessCheckKindValues.TinNotVerified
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

    [Fact(DisplayName = "NameOwnerValues should match NameOwner's names")]
    public void NameOwnerValues_ShouldMatchNameOwnerNames()
    {
        // Arrange
        string[] values = [NameOwnerValues.Software, NameOwnerValues.Website, NameOwnerValues.WebsiteName];

        // Act
        var names = NameOwner.List.Select(item => item.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "TaxProfileActionValues should match TaxProfileAction's names")]
    public void TaxProfileActionValues_ShouldMatchTaxProfileActionNames()
    {
        // Arrange
        string[] values = [TaxProfileActionValues.ManuallyVerified, TaxProfileActionValues.LegalNameChanged, TaxProfileActionValues.ReturnedToSoftware, TaxProfileActionValues.NicknameChanged];

        // Act
        var names = TaxProfileAction.List.Select(item => item.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "OwnedFieldValues should match OwnedField's names")]
    public void OwnedFieldValues_ShouldMatchOwnedFieldNames()
    {
        // Arrange
        string[] values = [OwnedFieldValues.FirstName, OwnedFieldValues.MiddleName, OwnedFieldValues.LastName, OwnedFieldValues.Suffix, OwnedFieldValues.Ssn];

        // Act
        var names = OwnedField.List.Select(item => item.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "TinStatusValues should be TinStatus's names plus noSsn")]
    public void TinStatusValues_ShouldMatchTinStatusNamesPlusNoSsn()
    {
        // Arrange
        string[] expected = [.. TinStatus.List.Select(status => status.Name), TinStatusValues.NoSsn];

        // Act
        var all = TinStatusValues.All;

        // Assert
        all.ShouldBe(expected, ignoreOrder: true);
    }

    [Fact(DisplayName = "TinStatusValues should match TinStatus's names, plus noSsn")]
    public void TinStatusValues_ShouldMatchTinStatus()
    {
        // Arrange
        string[] values = [.. TinStatusValues.All.Where(value => value != TinStatusValues.NoSsn)];

        // Act
        var names = TinStatus.List.Select(item => item.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "NameOwnerValues should match NameOwner's names")]
    public void NameOwnerValues_ShouldMatchNameOwner()
    {
        // Arrange
        string[] values = [.. new[] { NameOwnerValues.Software, NameOwnerValues.Website, NameOwnerValues.WebsiteName }];

        // Act
        var names = NameOwner.List.Select(item => item.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "TaxProfileActionValues should match TaxProfileAction's names")]
    public void TaxProfileActionValues_ShouldMatchTaxProfileAction()
    {
        // Arrange
        string[] values = [.. new[] { TaxProfileActionValues.ManuallyVerified, TaxProfileActionValues.LegalNameChanged, TaxProfileActionValues.ReturnedToSoftware, TaxProfileActionValues.NicknameChanged }];

        // Act
        var names = TaxProfileAction.List.Select(item => item.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "OwnedFieldValues should match OwnedField's names")]
    public void OwnedFieldValues_ShouldMatchOwnedField()
    {
        // Arrange
        string[] values = [.. new[] { OwnedFieldValues.FirstName, OwnedFieldValues.MiddleName, OwnedFieldValues.LastName, OwnedFieldValues.Suffix, OwnedFieldValues.Ssn }];

        // Act
        var names = OwnedField.List.Select(item => item.Name);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }

    [Fact(DisplayName = "NameSuffixValues should match NameSuffix's values")]
    public void NameSuffixValues_ShouldMatchNameSuffix()
    {
        // Arrange
        string[] values = [.. NameSuffixValues.All];

        // Act
        var names = NameSuffix.List.Select(item => item.Value);

        // Assert
        names.ShouldBe(values, ignoreOrder: true);
    }
}