using System.Globalization;

using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Storage;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentTests
{
    [Fact(DisplayName = "Create returns success when all inputs are valid")]
    public void Create_ShouldReturnSuccess_WhenInputsAreValid()
    {
        // Arrange
        var seasonId = SeasonId.New();

        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            seasonId,
            statsEligible: true,
            entryFee: 100m);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "Create assigns a new Id and the provided required properties")]
    public void Create_ShouldAssignIdAndRequiredProperties_WhenInputsAreValid()
    {
        // Arrange
        var seasonId = SeasonId.New();

        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            seasonId,
            statsEligible: true,
            entryFee: 100m);

        // Assert
        var tournament = result.Value;
        tournament.Id.ShouldNotBe(default);
        tournament.Name.ShouldBe(TournamentFactory.ValidName);
        tournament.TournamentType.ShouldBe(TournamentFactory.ValidTournamentType);
        tournament.StartDate.ShouldBe(TournamentFactory.ValidStartDate);
        tournament.EndDate.ShouldBe(TournamentFactory.ValidEndDate);
        tournament.SeasonId.ShouldBe(seasonId);
        tournament.StatsEligible.ShouldBeTrue();
        tournament.EntryFee.ShouldBe(100m);
    }

    [Fact(DisplayName = "Create assigns the optional properties when provided")]
    public void Create_ShouldAssignOptionalProperties_WhenProvided()
    {
        // Arrange
        var bowlingCenterId = CertificationNumberFactory.Create();
        var externalRegistrationUrl = new Uri("https://example.com/register");

        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m,
            bowlingCenterId: bowlingCenterId,
            externalRegistrationUrl: externalRegistrationUrl,
            patternLengthCategory: PatternLengthCategory.LongPattern,
            patternRatioCategory: PatternRatioCategory.Recreation);

        // Assert
        var tournament = result.Value;
        tournament.BowlingCenterId.ShouldBe(bowlingCenterId);
        tournament.ExternalRegistrationUrl.ShouldBe(externalRegistrationUrl);
        tournament.PatternLengthCategory.ShouldBe(PatternLengthCategory.LongPattern);
        tournament.PatternRatioCategory.ShouldBe(PatternRatioCategory.Recreation);
    }

#nullable disable
    [Theory(DisplayName = "Create returns Tournament.Name.Required when name is null, empty, or whitespace")]
    [InlineData(null, TestDisplayName = "name is null")]
    [InlineData("", TestDisplayName = "name is empty")]
    [InlineData("   ", TestDisplayName = "name is whitespace")]
    public void Create_ShouldReturnError_WhenNameIsNullOrWhiteSpace(string name)
    {
        // Act
        var result = Tournament.Create(
            name,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Name.Required");
    }
#nullable enable

    [Fact(DisplayName = "Create returns Tournament.EndDateBeforeStartDate when end date is before start date")]
    public void Create_ShouldReturnError_WhenEndDateIsBeforeStartDate()
    {
        // Arrange
        var startDate = new DateOnly(2025, 10, 5);
        var endDate = new DateOnly(2025, 10, 4);

        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            startDate,
            endDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.EndDateBeforeStartDate");
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata["StartDate"].ShouldBe("2025-10-05");
        result.FirstError.Metadata["EndDate"].ShouldBe("2025-10-04");
    }

    [Fact(DisplayName = "Create returns success when start date equals end date")]
    public void Create_ShouldReturnSuccess_WhenStartDateEqualsEndDate()
    {
        // Arrange
        var date = TournamentFactory.ValidStartDate;

        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            date,
            date,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "Create returns Tournament.InvalidEntryFee when entry fee is negative")]
    public void Create_ShouldReturnError_WhenEntryFeeIsNegative()
    {
        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: -1m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.InvalidEntryFee");
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata["EntryFee"].ShouldBe(-1m);
    }

    [Fact(DisplayName = "Create returns success when entry fee is zero")]
    public void Create_ShouldReturnSuccess_WhenEntryFeeIsZero()
    {
        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 0m);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "Create returns Tournament.InvalidNebaAddedMoney when NEBA added money is negative")]
    public void Create_ShouldReturnError_WhenNebaAddedMoneyIsNegative()
    {
        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m,
            nebaAddedMoney: -1m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.InvalidNebaAddedMoney");
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata["NebaAddedMoney"].ShouldBe(-1m);
    }

    [Fact(DisplayName = "Create assigns NEBA added money when provided")]
    public void Create_ShouldAssignNebaAddedMoney_WhenProvided()
    {
        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m,
            nebaAddedMoney: 500m);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.NebaAddedMoney.ShouldBe(500m);
    }

    [Fact(DisplayName = "Create defaults NEBA added money to zero when not provided")]
    public void Create_ShouldDefaultNebaAddedMoneyToZero_WhenNotProvided()
    {
        // Act
        var result = Tournament.Create(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.NebaAddedMoney.ShouldBe(0m);
    }

    [Fact(DisplayName = "Update returns success and reassigns fields when all inputs are valid")]
    public void Update_ShouldReturnSuccessAndReassignFields_WhenInputsAreValid()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var newSeasonId = SeasonId.New();
        var bowlingCenterId = CertificationNumberFactory.Create();
        var externalRegistrationUrl = new Uri("https://example.com/register");
        var newStartDate = new DateOnly(2026, 3, 1);
        var newEndDate = new DateOnly(2026, 3, 2);

        // Act
        var result = tournament.Update(
            name: "Updated Tournament Name",
            tournamentType: TournamentType.Doubles,
            startDate: newStartDate,
            endDate: newEndDate,
            seasonId: newSeasonId,
            statsEligible: false,
            entryFee: 250m,
            nebaAddedMoney: 1000m,
            bowlingCenterId: bowlingCenterId,
            externalRegistrationUrl: externalRegistrationUrl,
            logo: null,
            patternLengthCategory: PatternLengthCategory.LongPattern,
            patternRatioCategory: PatternRatioCategory.Sport,
            previousTournament: null);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.Name.ShouldBe("Updated Tournament Name");
        tournament.TournamentType.ShouldBe(TournamentType.Doubles);
        tournament.StartDate.ShouldBe(newStartDate);
        tournament.EndDate.ShouldBe(newEndDate);
        tournament.SeasonId.ShouldBe(newSeasonId);
        tournament.StatsEligible.ShouldBeFalse();
        tournament.EntryFee.ShouldBe(250m);
        tournament.NebaAddedMoney.ShouldBe(1000m);
        tournament.BowlingCenterId.ShouldBe(bowlingCenterId);
        tournament.ExternalRegistrationUrl.ShouldBe(externalRegistrationUrl);
        tournament.PatternLengthCategory.ShouldBe(PatternLengthCategory.LongPattern);
        tournament.PatternRatioCategory.ShouldBe(PatternRatioCategory.Sport);
    }

#nullable disable
    [Theory(DisplayName = "Update returns Tournament.Name.Required when name is null, empty, or whitespace")]
    [InlineData(null, TestDisplayName = "name is null")]
    [InlineData("", TestDisplayName = "name is empty")]
    [InlineData("   ", TestDisplayName = "name is whitespace")]
    public void Update_ShouldReturnError_WhenNameIsNullOrWhiteSpace(string name)
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.Update(
            name,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m,
            nebaAddedMoney: 0m,
            bowlingCenterId: null,
            externalRegistrationUrl: null,
            logo: null,
            patternLengthCategory: null,
            patternRatioCategory: null,
            previousTournament: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Name.Required");
    }
#nullable enable

    [Fact(DisplayName = "Update returns Tournament.EndDateBeforeStartDate when end date is before start date")]
    public void Update_ShouldReturnError_WhenEndDateIsBeforeStartDate()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var startDate = new DateOnly(2025, 10, 5);
        var endDate = new DateOnly(2025, 10, 4);

        // Act
        var result = tournament.Update(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            startDate,
            endDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m,
            nebaAddedMoney: 0m,
            bowlingCenterId: null,
            externalRegistrationUrl: null,
            logo: null,
            patternLengthCategory: null,
            patternRatioCategory: null,
            previousTournament: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.EndDateBeforeStartDate");
    }

    [Fact(DisplayName = "Update returns Tournament.InvalidEntryFee when entry fee is negative")]
    public void Update_ShouldReturnError_WhenEntryFeeIsNegative()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.Update(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: -1m,
            nebaAddedMoney: 0m,
            bowlingCenterId: null,
            externalRegistrationUrl: null,
            logo: null,
            patternLengthCategory: null,
            patternRatioCategory: null,
            previousTournament: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.InvalidEntryFee");
    }

    [Fact(DisplayName = "Update returns Tournament.InvalidNebaAddedMoney when NEBA added money is negative")]
    public void Update_ShouldReturnError_WhenNebaAddedMoneyIsNegative()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.Update(
            TournamentFactory.ValidName,
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            SeasonId.New(),
            statsEligible: true,
            entryFee: 100m,
            nebaAddedMoney: -1m,
            bowlingCenterId: null,
            externalRegistrationUrl: null,
            logo: null,
            patternLengthCategory: null,
            patternRatioCategory: null,
            previousTournament: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.InvalidNebaAddedMoney");
    }

    [Fact(DisplayName = "Update does not modify the sponsors collection")]
    public void Update_ShouldNotModifySponsorsCollection()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();
        tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 500m);

        // Act
        tournament.Update(
            "Updated Name",
            TournamentFactory.ValidTournamentType,
            TournamentFactory.ValidStartDate,
            TournamentFactory.ValidEndDate,
            tournament.SeasonId,
            statsEligible: true,
            entryFee: 100m,
            nebaAddedMoney: 0m,
            bowlingCenterId: null,
            externalRegistrationUrl: null,
            logo: null,
            patternLengthCategory: null,
            patternRatioCategory: null,
            previousTournament: null);

        // Assert
        tournament.Sponsors.ShouldContain(s => s.SponsorId == sponsorId);
    }

    [Fact(DisplayName = "AddSponsor returns success when sponsor is new")]
    public void AddSponsor_ShouldReturnSuccess_WhenSponsorIsNew()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();

        // Act
        var result = tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 500m);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddSponsor adds sponsor to the collection when sponsor is new")]
    public void AddSponsor_ShouldAddSponsorToCollection_WhenSponsorIsNew()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();

        // Act
        tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 500m);

        // Assert
        tournament.Sponsors.ShouldContain(s => s.SponsorId == sponsorId);
    }

    [Fact(DisplayName = "AddSponsor persists title sponsor flag and amount on the added sponsor")]
    public void AddSponsor_ShouldPersistSponsorDetails_WhenSponsorIsAdded()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();

        // Act
        tournament.AddSponsor(sponsorId, titleSponsor: true, sponsorshipAmount: 1000m);

        // Assert
        var added = tournament.Sponsors.Single(s => s.SponsorId == sponsorId);
        added.TitleSponsor.ShouldBeTrue();
        added.SponsorshipAmount.ShouldBe(1000m);
    }

    [Fact(DisplayName = "AddSponsor returns Tournament.SponsorAlreadyAdded when sponsor is already in the tournament")]
    public void AddSponsor_ShouldReturnError_WhenSponsorIsAlreadyAdded()
    {
        // Arrange
        var sponsorId = SponsorId.New();
        var tournament = TournamentFactory.Create();
        tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 250m);

        // Act
        var result = tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 250m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.SponsorAlreadyAdded");
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata.ShouldContainKey("SponsorId");
        result.FirstError.Metadata["SponsorId"].ShouldBe(sponsorId.ToString());
    }

    [Fact(DisplayName = "AddSponsor returns Tournament.TitleSponsorAlreadyAdded with existing title sponsor ID when a second title sponsor is added")]
    public void AddSponsor_ShouldReturnError_WhenTitleSponsorAlreadyExists()
    {
        // Arrange
        var existingTitleSponsorId = SponsorId.New();
        var tournament = TournamentFactory.Create();
        tournament.AddSponsor(existingTitleSponsorId, titleSponsor: true, sponsorshipAmount: 2000m);

        var newSponsorId = SponsorId.New();

        // Act
        var result = tournament.AddSponsor(newSponsorId, titleSponsor: true, sponsorshipAmount: 1500m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.TitleSponsorAlreadyAdded");
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata.ShouldContainKey("TitleSponsorId");
        result.FirstError.Metadata["TitleSponsorId"].ShouldBe(existingTitleSponsorId.ToString());
    }

    [Fact(DisplayName = "AddSponsor returns success when non-title sponsor is added alongside an existing title sponsor")]
    public void AddSponsor_ShouldReturnSuccess_WhenNonTitleSponsorAddedWithExistingTitleSponsor()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSponsor(SponsorId.New(), titleSponsor: true, sponsorshipAmount: 2000m);
        var regularSponsorId = SponsorId.New();

        // Act
        var result = tournament.AddSponsor(regularSponsorId, titleSponsor: false, sponsorshipAmount: 500m);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.Sponsors.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "AddSponsor allows multiple non-title sponsors")]
    public void AddSponsor_ShouldAllowMultipleNonTitleSponsors()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        tournament.AddSponsor(SponsorId.New(), titleSponsor: false, sponsorshipAmount: 100m);
        tournament.AddSponsor(SponsorId.New(), titleSponsor: false, sponsorshipAmount: 200m);
        var result = tournament.AddSponsor(SponsorId.New(), titleSponsor: false, sponsorshipAmount: 300m);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.Sponsors.Count.ShouldBe(3);
    }

    [Fact(DisplayName = "AddSponsor returns TournamentSponsor.NegativeSponsorshipAmount when sponsorship amount is negative")]
    public void AddSponsor_ShouldReturnError_WhenSponsorshipAmountIsNegative()
    {
        var tournament = TournamentFactory.Create();

        var result = tournament.AddSponsor(SponsorId.New(), titleSponsor: false, sponsorshipAmount: -1m);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentSponsor.NegativeSponsorshipAmount");
    }

    [Fact(DisplayName = "ChangeSponsorAmount updates only the specified sponsor's amount")]
    public void ChangeSponsorAmount_ShouldUpdateOnlySpecifiedSponsor_WhenSponsorIsAttached()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();
        var otherSponsorId = SponsorId.New();
        tournament.AddSponsor(sponsorId, titleSponsor: true, sponsorshipAmount: 500m);
        tournament.AddSponsor(otherSponsorId, titleSponsor: false, sponsorshipAmount: 750m);

        // Act
        var result = tournament.ChangeSponsorAmount(sponsorId, 1200m);

        // Assert
        result.IsError.ShouldBeFalse();
        var changed = tournament.Sponsors.Single(s => s.SponsorId == sponsorId);
        changed.SponsorshipAmount.ShouldBe(1200m);
        changed.TitleSponsor.ShouldBeTrue();
        tournament.Sponsors.Single(s => s.SponsorId == otherSponsorId).SponsorshipAmount.ShouldBe(750m);
    }

    [Fact(DisplayName = "ChangeSponsorAmount returns a conflict error when the sponsor is not attached")]
    public void ChangeSponsorAmount_ShouldReturnConflictError_WhenSponsorIsNotAttached()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.ChangeSponsorAmount(SponsorId.New(), 100m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.SponsorNotAttached");
    }

    [Fact(DisplayName = "ChangeSponsorAmount returns a validation error and keeps the amount when the amount is negative")]
    public void ChangeSponsorAmount_ShouldReturnValidationErrorAndKeepAmount_WhenAmountIsNegative()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();
        tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 500m);

        // Act
        var result = tournament.ChangeSponsorAmount(sponsorId, -1m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentSponsor.NegativeSponsorshipAmount");
        tournament.Sponsors.Single().SponsorshipAmount.ShouldBe(500m);
    }

    [Fact(DisplayName = "AddSponsor returns TournamentSponsor.SponsorshipAmountTooLarge when the amount exceeds the maximum")]
    public void AddSponsor_ShouldReturnError_WhenSponsorshipAmountIsTooLarge()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.AddSponsor(SponsorId.New(), titleSponsor: false, sponsorshipAmount: 100_000m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentSponsor.SponsorshipAmountTooLarge");
    }

    [Fact(DisplayName = "ChangeSponsorAmount returns a validation error and keeps the amount when the amount exceeds the maximum")]
    public void ChangeSponsorAmount_ShouldReturnValidationErrorAndKeepAmount_WhenAmountIsTooLarge()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();
        tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 500m);

        // Act
        var result = tournament.ChangeSponsorAmount(sponsorId, 250_000m);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentSponsor.SponsorshipAmountTooLarge");
        tournament.Sponsors.Single().SponsorshipAmount.ShouldBe(500m);
    }

    [Fact(DisplayName = "RemoveSponsor returns Deleted when sponsor is attached")]
    public void RemoveSponsor_ShouldReturnDeleted_WhenSponsorIsAttached()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();
        tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 500m);

        // Act
        var result = tournament.RemoveSponsor(sponsorId);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(Result.Deleted);
    }

    [Fact(DisplayName = "RemoveSponsor removes sponsor from the collection when sponsor is attached")]
    public void RemoveSponsor_ShouldRemoveSponsorFromCollection_WhenSponsorIsAttached()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();
        tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 500m);

        // Act
        tournament.RemoveSponsor(sponsorId);

        // Assert
        tournament.Sponsors.ShouldNotContain(s => s.SponsorId == sponsorId);
    }

    [Fact(DisplayName = "RemoveSponsor only removes the specified sponsor, leaving others intact")]
    public void RemoveSponsor_ShouldOnlyRemoveSpecifiedSponsor_WhenMultipleSponsorsAttached()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorIdToRemove = SponsorId.New();
        var sponsorIdToKeep = SponsorId.New();
        tournament.AddSponsor(sponsorIdToRemove, titleSponsor: false, sponsorshipAmount: 500m);
        tournament.AddSponsor(sponsorIdToKeep, titleSponsor: false, sponsorshipAmount: 750m);

        // Act
        tournament.RemoveSponsor(sponsorIdToRemove);

        // Assert
        tournament.Sponsors.Count.ShouldBe(1);
        tournament.Sponsors.ShouldContain(s => s.SponsorId == sponsorIdToKeep);
    }

    [Fact(DisplayName = "RemoveSponsor returns Tournament.SponsorNotAttached when sponsor was never added")]
    public void RemoveSponsor_ShouldReturnError_WhenSponsorWasNeverAdded()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();

        // Act
        var result = tournament.RemoveSponsor(sponsorId);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.SponsorNotAttached");
        result.FirstError.Metadata.ShouldNotBeNull();
        result.FirstError.Metadata.ShouldContainKey("SponsorId");
        result.FirstError.Metadata["SponsorId"].ShouldBe(sponsorId.ToString());
    }

    [Fact(DisplayName = "RemoveSponsor returns Tournament.SponsorNotAttached when sponsor was already removed")]
    public void RemoveSponsor_ShouldReturnError_WhenSponsorWasAlreadyRemoved()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var sponsorId = SponsorId.New();
        tournament.AddSponsor(sponsorId, titleSponsor: false, sponsorshipAmount: 500m);
        tournament.RemoveSponsor(sponsorId);

        // Act
        var result = tournament.RemoveSponsor(sponsorId);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.SponsorNotAttached");
    }

    [Fact(DisplayName = "AddOilPattern returns Success when oil pattern is new")]
    public void AddOilPattern_ShouldReturnSuccess_WhenOilPatternIsNew()
    {
        var tournament = TournamentFactory.Create();

        var result = tournament.AddOilPattern(OilPatternId.New(), TournamentRound.Qualifying);

        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddOilPattern adds oil pattern to collection when pattern is new")]
    public void AddOilPattern_ShouldAddToCollection_WhenOilPatternIsNew()
    {
        var tournament = TournamentFactory.Create();
        var oilPatternId = OilPatternId.New();

        tournament.AddOilPattern(oilPatternId, TournamentRound.Qualifying);

        tournament.OilPatterns.ShouldContain(op => op.OilPatternId == oilPatternId);
    }

    [Fact(DisplayName = "AddOilPattern adds specified rounds to the new oil pattern")]
    public void AddOilPattern_ShouldAddSpecifiedRounds_WhenOilPatternIsNew()
    {
        var tournament = TournamentFactory.Create();
        var oilPatternId = OilPatternId.New();

        tournament.AddOilPattern(oilPatternId, TournamentRound.Qualifying, TournamentRound.MatchPlay);

        var added = tournament.OilPatterns.Single(op => op.OilPatternId == oilPatternId);
        added.TournamentRounds.ShouldContain(TournamentRound.Qualifying);
        added.TournamentRounds.ShouldContain(TournamentRound.MatchPlay);
    }

    [Fact(DisplayName = "AddOilPattern returns Success and adds round to existing pattern without creating a duplicate")]
    public void AddOilPattern_ShouldAddRoundToExistingPattern_WhenPatternAlreadyExists()
    {
        var tournament = TournamentFactory.Create();
        var oilPatternId = OilPatternId.New();
        tournament.AddOilPattern(oilPatternId, TournamentRound.Qualifying);

        var result = tournament.AddOilPattern(oilPatternId, TournamentRound.MatchPlay);

        result.IsError.ShouldBeFalse();
        tournament.OilPatterns.Count.ShouldBe(1);
        tournament.OilPatterns.Single().TournamentRounds.ShouldContain(TournamentRound.MatchPlay);
    }

    [Fact(DisplayName = "AddOilPattern returns TournamentOilPattern.RoundAlreadyAssociated when round is already on the existing pattern")]
    public void AddOilPattern_ShouldReturnError_WhenRoundAlreadyAssociatedWithExistingPattern()
    {
        var tournament = TournamentFactory.Create();
        var oilPatternId = OilPatternId.New();
        tournament.AddOilPattern(oilPatternId, TournamentRound.Qualifying);

        var result = tournament.AddOilPattern(oilPatternId, TournamentRound.Qualifying);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentOilPattern.RoundAlreadyAssociated");
    }

    [Fact(DisplayName = "AddOilPattern returns TournamentOilPattern.NoRoundsSpecified when no rounds are provided")]
    public void AddOilPattern_ShouldReturnError_WhenNoRoundsSpecified()
    {
        var tournament = TournamentFactory.Create();

        var result = tournament.AddOilPattern(OilPatternId.New());

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentOilPattern.NoRoundsSpecified");
    }

    [Fact(DisplayName = "AddSquad returns success when the bowling date/time is within range and unused")]
    public void AddSquad_ShouldReturnSuccess_WhenDateTimeIsValid()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var bowlingDateTime = TournamentFactory.ValidStartDate.ToDateTime(new TimeOnly(17, 0), DateTimeKind.Utc);

        // Act
        var result = tournament.AddSquad(bowlingDateTime, maxEntries: 32, legacyId: 42);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddSquad adds the squad to the collection with the provided details")]
    public void AddSquad_ShouldAddSquadToCollection_WhenDateTimeIsValid()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var bowlingDateTime = TournamentFactory.ValidStartDate.ToDateTime(new TimeOnly(17, 0), DateTimeKind.Utc);

        // Act
        tournament.AddSquad(bowlingDateTime, maxEntries: 32, legacyId: 42);

        // Assert
        var squad = tournament.Squads.Single(s => s.BowlingDateTimeUtc == bowlingDateTime);
        squad.MaxEntries.ShouldBe(32);
        squad.LegacyId.ShouldBe(42);
    }

    [Fact(DisplayName = "AddSquad returns Tournament.Squad.DateOutOfRange when the date is before the tournament start date")]
    public void AddSquad_ShouldReturnError_WhenDateIsBeforeStartDate()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var bowlingDateTime = TournamentFactory.ValidStartDate.AddDays(-1).ToDateTime(new TimeOnly(17, 0), DateTimeKind.Utc);

        // Act
        var result = tournament.AddSquad(bowlingDateTime, maxEntries: null, legacyId: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Squad.DateOutOfRange");
    }

    [Fact(DisplayName = "AddSquad returns Tournament.Squad.DateOutOfRange when the date is after the tournament end date")]
    public void AddSquad_ShouldReturnError_WhenDateIsAfterEndDate()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var bowlingDateTime = TournamentFactory.ValidEndDate.AddDays(1).ToDateTime(new TimeOnly(17, 0), DateTimeKind.Utc);

        // Act
        var result = tournament.AddSquad(bowlingDateTime, maxEntries: null, legacyId: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Squad.DateOutOfRange");
    }

    // Each tournament is two days long. The summer and winter cases sit either side of UTC midnight;
    // the 2025 ones starting or ending on March 9 and November 2 cover both daylight saving changes.
    [Theory(DisplayName = "AddSquad accepts a squad whose Eastern date is one of the tournament's dates")]
    [InlineData("2025-07-12", "2025-07-12T00:00:00-04:00", TestDisplayName = "First day at midnight, summer")]
    [InlineData("2025-07-12", "2025-07-13T20:00:00-04:00", TestDisplayName = "Last day at 8 PM, summer")]
    [InlineData("2025-07-12", "2025-07-13T23:59:00-04:00", TestDisplayName = "Last day before midnight, summer")]
    [InlineData("2025-01-11", "2025-01-11T00:00:00-05:00", TestDisplayName = "First day at midnight, winter")]
    [InlineData("2025-01-11", "2025-01-12T19:00:00-05:00", TestDisplayName = "Last day at 7 PM, winter")]
    [InlineData("2025-01-11", "2025-01-12T20:00:00-05:00", TestDisplayName = "Last day at 8 PM, winter")]
    [InlineData("2025-01-11", "2025-01-12T23:59:00-05:00", TestDisplayName = "Last day before midnight, winter")]
    [InlineData("2025-03-07", "2025-03-08T20:00:00-05:00", TestDisplayName = "Day before spring forward")]
    [InlineData("2025-03-08", "2025-03-09T20:00:00-04:00", TestDisplayName = "Day of spring forward")]
    [InlineData("2025-10-31", "2025-11-01T20:00:00-04:00", TestDisplayName = "Day before fall back")]
    [InlineData("2025-11-01", "2025-11-02T20:00:00-05:00", TestDisplayName = "Day of fall back")]
    public void AddSquad_ShouldReturnSuccess_WhenEasternDateIsWithinTournament(string startDate, string bowlingDateTime)
    {
        // Arrange
        var start = DateOnly.Parse(startDate, CultureInfo.InvariantCulture);
        var tournament = TournamentFactory.Create(startDate: start, endDate: start.AddDays(1));

        // Act
        var result = tournament.AddSquad(
            DateTimeOffset.Parse(bowlingDateTime, CultureInfo.InvariantCulture).ToUniversalTime(),
            maxEntries: null,
            legacyId: null);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Theory(DisplayName = "AddSquad refuses a squad whose Eastern date is outside the tournament's dates")]
    [InlineData("2025-07-12", "2025-07-11T20:00:00-04:00", TestDisplayName = "Evening before the first day, summer")]
    [InlineData("2025-07-12", "2025-07-14T00:00:00-04:00", TestDisplayName = "Day after at midnight, summer")]
    [InlineData("2025-01-11", "2025-01-10T20:00:00-05:00", TestDisplayName = "Evening before the first day, winter")]
    [InlineData("2025-01-11", "2025-01-13T00:00:00-05:00", TestDisplayName = "Day after at midnight, winter")]
    public void AddSquad_ShouldReturnError_WhenEasternDateIsOutsideTournament(string startDate, string bowlingDateTime)
    {
        // Arrange
        var start = DateOnly.Parse(startDate, CultureInfo.InvariantCulture);
        var tournament = TournamentFactory.Create(startDate: start, endDate: start.AddDays(1));

        // Act
        var result = tournament.AddSquad(
            DateTimeOffset.Parse(bowlingDateTime, CultureInfo.InvariantCulture).ToUniversalTime(),
            maxEntries: null,
            legacyId: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Squad.DateOutOfRange");
    }

    [Fact(DisplayName = "AddSquad returns Tournament.Squad.DateTimeAlreadyUsed when another squad already bowls at that date/time")]
    public void AddSquad_ShouldReturnError_WhenDateTimeAlreadyUsed()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var bowlingDateTime = SquadFactory.ValidBowlingDateTime;
        tournament.AddSquad(bowlingDateTime, maxEntries: null, legacyId: null);

        // Act
        var result = tournament.AddSquad(bowlingDateTime, maxEntries: null, legacyId: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Squad.DateTimeAlreadyUsed");
    }

    [Fact(DisplayName = "AddSquad does not add a colliding squad to the collection")]
    public void AddSquad_ShouldNotAddSquadToCollection_WhenDateTimeAlreadyUsed()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var bowlingDateTime = SquadFactory.ValidBowlingDateTime;
        tournament.AddSquad(bowlingDateTime, maxEntries: null, legacyId: null);

        // Act
        tournament.AddSquad(bowlingDateTime, maxEntries: null, legacyId: null);

        // Assert
        tournament.Squads.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "AddSquad returns Squad.MaxEntries.Invalid when max entries is not positive")]
    public void AddSquad_ShouldReturnError_WhenMaxEntriesIsNotPositive()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: 0, legacyId: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Squad.MaxEntries.Invalid");
    }

    [Fact(DisplayName = "UpdateSquad returns Updated and reassigns fields when inputs are valid")]
    public void UpdateSquad_ShouldReturnUpdatedAndReassignFields_WhenInputsAreValid()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: 16, legacyId: null);
        var squad = tournament.Squads.Single();
        var newBowlingDateTime = TournamentFactory.ValidEndDate.ToDateTime(new TimeOnly(17, 0), DateTimeKind.Utc);

        // Act
        var result = tournament.UpdateSquad(squad.Id, newBowlingDateTime, maxEntries: 64);

        // Assert
        result.IsError.ShouldBeFalse();
        squad.BowlingDateTimeUtc.ShouldBe(newBowlingDateTime);
        squad.MaxEntries.ShouldBe(64);
    }

    [Fact(DisplayName = "UpdateSquad accepts 8 PM Eastern on the last day, which is the next day in UTC")]
    public void UpdateSquad_ShouldReturnUpdated_WhenNewDateTimeIsLastDayEvening()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: null, legacyId: null);
        var squad = tournament.Squads.Single();
        var lastDayEvening = new DateTimeOffset(
            TournamentFactory.ValidEndDate.ToDateTime(new TimeOnly(20, 0)),
            TimeSpan.FromHours(-4));

        // Act
        var result = tournament.UpdateSquad(squad.Id, lastDayEvening, maxEntries: null);

        // Assert
        result.IsError.ShouldBeFalse();
        squad.BowlingDateTimeUtc.ShouldBe(lastDayEvening);
    }

    [Fact(DisplayName = "UpdateSquad converts a non-UTC bowling date/time to UTC")]
    public void UpdateSquad_ShouldConvertBowlingDateTimeToUtc_WhenNewDateTimeHasNonZeroOffset()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: null, legacyId: null);
        var squad = tournament.Squads.Single();
        var nonUtcBowlingDateTime = new DateTimeOffset(
            TournamentFactory.ValidStartDate.ToDateTime(TimeOnly.MinValue),
            TimeSpan.FromHours(-4));

        // Act
        var result = tournament.UpdateSquad(squad.Id, nonUtcBowlingDateTime, maxEntries: null);

        // Assert
        result.IsError.ShouldBeFalse();
        squad.BowlingDateTimeUtc.Offset.ShouldBe(TimeSpan.Zero);
        squad.BowlingDateTimeUtc.ShouldBe(nonUtcBowlingDateTime.ToUniversalTime());
    }

    [Fact(DisplayName = "UpdateSquad returns Tournament.Squad.NotFound when the squad doesn't exist")]
    public void UpdateSquad_ShouldReturnError_WhenSquadNotFound()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.UpdateSquad(SquadId.New(), SquadFactory.ValidBowlingDateTime, maxEntries: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Squad.NotFound");
    }

    [Fact(DisplayName = "UpdateSquad returns Tournament.Squad.DateOutOfRange when the new date falls outside the tournament's range")]
    public void UpdateSquad_ShouldReturnError_WhenDateIsOutOfRange()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: null, legacyId: null);
        var squad = tournament.Squads.Single();
        var outOfRangeDateTime = TournamentFactory.ValidEndDate.AddDays(1).ToDateTime(new TimeOnly(17, 0), DateTimeKind.Utc);

        // Act
        var result = tournament.UpdateSquad(squad.Id, outOfRangeDateTime, maxEntries: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Squad.DateOutOfRange");
    }

    [Fact(DisplayName = "UpdateSquad returns Tournament.Squad.DateTimeAlreadyUsed when another squad already bowls at the new date/time")]
    public void UpdateSquad_ShouldReturnError_WhenDateTimeCollidesWithAnotherSquad()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var firstBowlingDateTime = SquadFactory.ValidBowlingDateTime;
        var secondBowlingDateTime = firstBowlingDateTime.AddHours(2);
        tournament.AddSquad(firstBowlingDateTime, maxEntries: null, legacyId: null);
        tournament.AddSquad(secondBowlingDateTime, maxEntries: null, legacyId: null);
        var squadToUpdate = tournament.Squads.Single(s => s.BowlingDateTimeUtc == secondBowlingDateTime);

        // Act
        var result = tournament.UpdateSquad(squadToUpdate.Id, firstBowlingDateTime, maxEntries: null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Squad.DateTimeAlreadyUsed");
    }

    [Fact(DisplayName = "UpdateSquad returns Updated when the new date/time is unchanged from the squad's own current date/time")]
    public void UpdateSquad_ShouldReturnUpdated_WhenDateTimeIsUnchangedFromOwnSquad()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: 16, legacyId: null);
        var squad = tournament.Squads.Single();

        // Act
        var result = tournament.UpdateSquad(squad.Id, SquadFactory.ValidBowlingDateTime, maxEntries: 32);

        // Assert
        result.IsError.ShouldBeFalse();
        squad.MaxEntries.ShouldBe(32);
    }

    [Fact(DisplayName = "UpdateSquad returns Squad.MaxEntries.Invalid when max entries is not positive")]
    public void UpdateSquad_ShouldReturnError_WhenMaxEntriesIsNotPositive()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: null, legacyId: null);
        var squad = tournament.Squads.Single();

        // Act
        var result = tournament.UpdateSquad(squad.Id, SquadFactory.ValidBowlingDateTime, maxEntries: -1);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Squad.MaxEntries.Invalid");
    }

    [Fact(DisplayName = "RemoveSquad returns Deleted when the squad exists")]
    public void RemoveSquad_ShouldReturnDeleted_WhenSquadExists()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: null, legacyId: null);
        var squad = tournament.Squads.Single();

        // Act
        var result = tournament.RemoveSquad(squad.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(Result.Deleted);
    }

    [Fact(DisplayName = "RemoveSquad removes the squad from the collection when it exists")]
    public void RemoveSquad_ShouldRemoveSquadFromCollection_WhenSquadExists()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: null, legacyId: null);
        var squad = tournament.Squads.Single();

        // Act
        tournament.RemoveSquad(squad.Id);

        // Assert
        tournament.Squads.ShouldNotContain(s => s.Id == squad.Id);
    }

    [Fact(DisplayName = "RemoveSquad only removes the specified squad, leaving others intact")]
    public void RemoveSquad_ShouldOnlyRemoveSpecifiedSquad_WhenMultipleSquadsExist()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime, maxEntries: null, legacyId: null);
        tournament.AddSquad(SquadFactory.ValidBowlingDateTime.AddHours(2), maxEntries: null, legacyId: null);
        var squadToRemove = tournament.Squads.First();
        var squadToKeep = tournament.Squads.Last();

        // Act
        tournament.RemoveSquad(squadToRemove.Id);

        // Assert
        tournament.Squads.Count.ShouldBe(1);
        tournament.Squads.ShouldContain(s => s.Id == squadToKeep.Id);
    }

    [Fact(DisplayName = "RemoveSquad returns Tournament.Squad.NotFound when the squad doesn't exist")]
    public void RemoveSquad_ShouldReturnError_WhenSquadNotFound()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.RemoveSquad(SquadId.New());

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Squad.NotFound");
    }

    [Fact(DisplayName = "CompleteTournament returns success when the tournament is not already finalized")]
    public void CompleteTournament_ShouldReturnSuccess_WhenNotAlreadyFinalized()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.CompleteTournament(entryCount: 100);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "CompleteTournament marks the tournament completed when not already finalized")]
    public void CompleteTournament_ShouldMarkCompleted_WhenNotAlreadyFinalized()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        tournament.CompleteTournament(entryCount: 100);

        // Assert
        tournament.Status.ShouldBe(TournamentStatus.Completed);
    }

    [Fact(DisplayName = "CompleteTournament sets TitleEligible to true when entries meet the tournament type's MinimumEntries")]
    public void CompleteTournament_ShouldSetTitleEligibleTrue_WhenEntriesMeetMinimum()
    {
        // Arrange
        var tournament = TournamentFactory.Create(tournamentType: TournamentType.Doubles);

        // Act
        tournament.CompleteTournament(entryCount: TournamentType.Doubles.MinimumEntries);

        // Assert
        tournament.TitleEligible.ShouldBeTrue();
    }

    [Fact(DisplayName = "CompleteTournament sets TitleEligible to false when entries fall short of the tournament type's MinimumEntries")]
    public void CompleteTournament_ShouldSetTitleEligibleFalse_WhenEntriesFallShortOfMinimum()
    {
        // Arrange
        var tournament = TournamentFactory.Create(tournamentType: TournamentType.Doubles);

        // Act
        tournament.CompleteTournament(entryCount: TournamentType.Doubles.MinimumEntries - 1);

        // Assert
        tournament.TitleEligible.ShouldBeFalse();
    }

    [Theory(DisplayName = "CompleteTournament returns Tournament.AlreadyFinalized when the tournament is already finalized")]
    [InlineData(nameof(TournamentStatus.Completed))]
    [InlineData(nameof(TournamentStatus.Truncated))]
    [InlineData(nameof(TournamentStatus.Cancelled))]
    public void CompleteTournament_ShouldReturnError_WhenAlreadyFinalized(string statusName)
    {
        // Arrange
        var status = TournamentStatus.FromName(statusName);
        var tournament = TournamentFactory.Create(status: status);

        // Act
        var result = tournament.CompleteTournament(entryCount: 100);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.AlreadyFinalized");
    }

    [Fact(DisplayName = "TruncateTournament returns success when the tournament is not already finalized")]
    public void TruncateTournament_ShouldReturnSuccess_WhenNotAlreadyFinalized()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.TruncateTournament();

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "TruncateTournament marks the tournament truncated and never title eligible")]
    public void TruncateTournament_ShouldMarkTruncatedAndNotTitleEligible_WhenNotAlreadyFinalized()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        tournament.TruncateTournament();

        // Assert
        tournament.Status.ShouldBe(TournamentStatus.Truncated);
        tournament.TitleEligible.ShouldBeFalse();
    }

    [Theory(DisplayName = "TruncateTournament returns Tournament.AlreadyFinalized when the tournament is already finalized")]
    [InlineData(nameof(TournamentStatus.Completed))]
    [InlineData(nameof(TournamentStatus.Truncated))]
    [InlineData(nameof(TournamentStatus.Cancelled))]
    public void TruncateTournament_ShouldReturnError_WhenAlreadyFinalized(string statusName)
    {
        // Arrange
        var status = TournamentStatus.FromName(statusName);
        var tournament = TournamentFactory.Create(status: status);

        // Act
        var result = tournament.TruncateTournament();

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.AlreadyFinalized");
    }

    [Fact(DisplayName = "CancelTournament returns success when the tournament is not already finalized")]
    public void CancelTournament_ShouldReturnSuccess_WhenNotAlreadyFinalized()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.CancelTournament();

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "CancelTournament marks the tournament cancelled and never title eligible")]
    public void CancelTournament_ShouldMarkCancelledAndNotTitleEligible_WhenNotAlreadyFinalized()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        tournament.CancelTournament();

        // Assert
        tournament.Status.ShouldBe(TournamentStatus.Cancelled);
        tournament.TitleEligible.ShouldBeFalse();
    }

    [Fact(DisplayName = "CancelTournament clears the previous tournament so a replacement can use it")]
    public void CancelTournament_ShouldClearPreviousTournament_WhenCancelled()
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            previousTournament: PreviousTournamentFactsFactory.Create(
                TournamentId.New(), TournamentType.Singles, new DateOnly(2000, 1, 1)));
        tournament.PreviousTournamentId.ShouldNotBeNull();

        // Act
        tournament.CancelTournament();

        // Assert
        tournament.PreviousTournamentId.ShouldBeNull();
    }

    [Theory(DisplayName = "CancelTournament returns Tournament.AlreadyFinalized when the tournament is already finalized")]
    [InlineData(nameof(TournamentStatus.Completed))]
    [InlineData(nameof(TournamentStatus.Truncated))]
    [InlineData(nameof(TournamentStatus.Cancelled))]
    public void CancelTournament_ShouldReturnError_WhenAlreadyFinalized(string statusName)
    {
        // Arrange
        var status = TournamentStatus.FromName(statusName);
        var tournament = TournamentFactory.Create(status: status);

        // Act
        var result = tournament.CancelTournament();

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.AlreadyFinalized");
    }

    [Theory(DisplayName = "AddResult returns Tournament.NotFinalized when the tournament is not finalized")]
    [InlineData(nameof(TournamentStatus.Scheduled))]
    [InlineData(nameof(TournamentStatus.Cancelled))]
    public void AddResult_ShouldReturnError_WhenTournamentNotFinalized(string statusName)
    {
        // Arrange
        var status = TournamentStatus.FromName(statusName);
        var tournament = TournamentFactory.Create(status: status);

        // Act
        var result = tournament.AddResult(BowlerId.New(), place: 1, prizeMoney: 100m, points: 10);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.NotFinalized");
    }

    [Theory(DisplayName = "AddResult returns success when the tournament is finalized and the bowler has no result yet")]
    [InlineData(nameof(TournamentStatus.Completed))]
    [InlineData(nameof(TournamentStatus.Truncated))]
    public void AddResult_ShouldReturnSuccess_WhenTournamentFinalizedAndBowlerHasNoResult(string statusName)
    {
        // Arrange
        var status = TournamentStatus.FromName(statusName);
        var tournament = TournamentFactory.Create(status: status);

        // Act
        var result = tournament.AddResult(BowlerId.New(), place: 1, prizeMoney: 100m, points: 10);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddResult adds the result to Results when the tournament is completed")]
    public void AddResult_ShouldAddResultToResults_WhenTournamentCompleted()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.CompleteTournament(entryCount: 100);
        var bowlerId = BowlerId.New();

        // Act
        tournament.AddResult(bowlerId, place: 1, prizeMoney: 100m, points: 10);

        // Assert
        tournament.Results.ShouldContain(r => r.BowlerId == bowlerId && r.Place == 1 && r.PrizeMoney == 100m && r.Points == 10);
    }

    [Fact(DisplayName = "AddResult returns Tournament.Result.AlreadyRecorded when the bowler already has a result")]
    public void AddResult_ShouldReturnError_WhenBowlerAlreadyHasResult()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.CompleteTournament(entryCount: 100);
        var bowlerId = BowlerId.New();
        tournament.AddResult(bowlerId, place: 1, prizeMoney: 100m, points: 10);

        // Act
        var result = tournament.AddResult(bowlerId, place: 2, prizeMoney: 50m, points: 5);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.Result.AlreadyRecorded");
    }

    [Fact(DisplayName = "AddResult returns TournamentResult.Place.Invalid when the place is not positive")]
    public void AddResult_ShouldReturnError_WhenPlaceIsNotPositive()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.CompleteTournament(entryCount: 100);

        // Act
        var result = tournament.AddResult(BowlerId.New(), place: 0, prizeMoney: 100m, points: 10);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentResult.Place.Invalid");
    }

    [Theory(DisplayName = "UpsertResult returns Tournament.NotFinalized when the tournament is not finalized")]
    [InlineData("Scheduled")]
    [InlineData("Cancelled")]
    public void UpsertResult_ShouldReturnError_WhenTournamentNotFinalized(string statusName)
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.FromName(statusName));

        // Act
        var result = tournament.UpsertResult(BowlerId.New(), place: 1, prizeMoney: 100m, points: 10);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.NotFinalized");
    }

    [Fact(DisplayName = "UpsertResult adds the result when the bowler has no result yet")]
    public void UpsertResult_ShouldAddResult_WhenBowlerHasNoResult()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.CompleteTournament(entryCount: 100);
        var bowlerId = BowlerId.New();

        // Act
        var result = tournament.UpsertResult(bowlerId, place: 1, prizeMoney: 100m, points: 10);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.Results.ShouldHaveSingleItem()
            .ShouldSatisfyAllConditions(
                r => r.BowlerId.ShouldBe(bowlerId),
                r => r.Place.ShouldBe(1),
                r => r.PrizeMoney.ShouldBe(100m),
                r => r.Points.ShouldBe(10));
    }

    [Fact(DisplayName = "UpsertResult updates place, prize money and points in place when the bowler already has a result")]
    public void UpsertResult_ShouldUpdateExistingResult_WhenBowlerAlreadyHasResult()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.CompleteTournament(entryCount: 100);
        var bowlerId = BowlerId.New();
        tournament.AddResult(bowlerId, place: 1, prizeMoney: 100m, points: 10);
        var originalId = tournament.Results.Single().Id;

        // Act
        var result = tournament.UpsertResult(bowlerId, place: 2, prizeMoney: 50m, points: 25);

        // Assert
        result.IsError.ShouldBeFalse();
        var updated = tournament.Results.ShouldHaveSingleItem();
        updated.Id.ShouldBe(originalId);
        updated.Place.ShouldBe(2);
        updated.PrizeMoney.ShouldBe(50m);
        updated.Points.ShouldBe(25);
    }

    [Fact(DisplayName = "UpsertResult leaves the existing result unchanged when the new values are invalid")]
    public void UpsertResult_ShouldKeepExistingResult_WhenNewValuesInvalid()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        tournament.CompleteTournament(entryCount: 100);
        var bowlerId = BowlerId.New();
        tournament.AddResult(bowlerId, place: 1, prizeMoney: 100m, points: 10);

        // Act
        var result = tournament.UpsertResult(bowlerId, place: 2, prizeMoney: 50m, points: -1);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentResult.Points.Invalid");
        var unchanged = tournament.Results.ShouldHaveSingleItem();
        unchanged.Place.ShouldBe(1);
        unchanged.PrizeMoney.ShouldBe(100m);
        unchanged.Points.ShouldBe(10);
    }

    [Fact(DisplayName = "ChangeLogo replaces the logo and leaves the other fields unchanged")]
    public void ChangeLogo_ShouldReplaceLogo_WhenLogoProvided()
    {
        // Arrange
        var previousLogo = StoredFileFactory.Create(container: "tournament-logos", path: "old.png");
        var newLogo = StoredFileFactory.Create(container: "tournament-logos", path: "new.png");
        var tournament = TournamentFactory.Create(logo: previousLogo);
        var name = tournament.Name;
        var startDate = tournament.StartDate;

        // Act
        tournament.ChangeLogo(newLogo);

        // Assert
        tournament.Logo.ShouldBe(newLogo);
        tournament.Name.ShouldBe(name);
        tournament.StartDate.ShouldBe(startDate);
    }

    [Fact(DisplayName = "ChangeLogo clears the logo when null is passed")]
    public void ChangeLogo_ShouldClearLogo_WhenNull()
    {
        // Arrange
        var tournament = TournamentFactory.Create(logo: StoredFileFactory.Create());

        // Act
        tournament.ChangeLogo(null);

        // Assert
        tournament.Logo.ShouldBeNull();
    }

    [Fact(DisplayName = "SetSquadSettings records both values on a finished tournament")]
    public void SetSquadSettings_ShouldRecordValues_WhenTournamentIsFinished()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);

        // Act
        var result = tournament.SetSquadSettings(5, 7.5m, 5m, FinalsFormat.Eliminator);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.GamesPerSquad.ShouldBe((short)5);
        tournament.SquadCutRatio.ShouldBe(7.5m);
        tournament.FinalsRatio.ShouldBe(5m);
        tournament.FinalsFormat.ShouldBe(FinalsFormat.Eliminator);
    }

    [Fact(DisplayName = "SetSquadSettings clears both values when given nulls")]
    public void SetSquadSettings_ShouldClearValues_WhenNull()
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            gamesPerSquad: 5, squadCutRatio: 7m, finalsRatio: 5m, finalsFormat: FinalsFormat.Bracket);

        // Act
        var result = tournament.SetSquadSettings(null, null, null, null);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.GamesPerSquad.ShouldBeNull();
        tournament.SquadCutRatio.ShouldBeNull();
        tournament.FinalsRatio.ShouldBeNull();
        tournament.FinalsFormat.ShouldBeNull();
    }

    [Fact(DisplayName = "SetSquadSettings refuses a ratio the column cannot hold")]
    public void SetSquadSettings_ShouldReturnError_WhenRatioIsTooLarge()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.SetSquadSettings(5, 100m, null, null);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.SquadCutRatioOutOfRange);
    }

    [Fact(DisplayName = "SetSquadSettings refuses fewer than one game per squad")]
    public void SetSquadSettings_ShouldReturnError_WhenGamesPerSquadIsZero()
    {
        // Arrange
        var tournament = TournamentFactory.Create(gamesPerSquad: 5, squadCutRatio: 7m);

        // Act
        var result = tournament.SetSquadSettings(0, 7m, null, null);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.GamesPerSquadOutOfRange);
        tournament.GamesPerSquad.ShouldBe((short)5);
    }

    [Fact(DisplayName = "SetSquadSettings refuses a squad cut ratio below one")]
    public void SetSquadSettings_ShouldReturnError_WhenRatioIsBelowOne()
    {
        // Arrange
        var tournament = TournamentFactory.Create(gamesPerSquad: 5, squadCutRatio: 7m);

        // Act
        var result = tournament.SetSquadSettings(5, 0.9m, null, null);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.SquadCutRatioOutOfRange);
        tournament.SquadCutRatio.ShouldBe(7m);
    }

    [Theory(DisplayName = "SetSquadSettings refuses a finals ratio outside 1 to 99.9")]
    [InlineData(0.9, TestDisplayName = "below one")]
    [InlineData(100, TestDisplayName = "too large")]
    public void SetSquadSettings_ShouldReturnError_WhenFinalsRatioIsOutOfRange(double ratio)
    {
        // Arrange
        var tournament = TournamentFactory.Create(gamesPerSquad: 5, squadCutRatio: 7m, finalsRatio: 5m);

        // Act
        var result = tournament.SetSquadSettings(5, 7m, (decimal)ratio, null);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.FinalsRatioOutOfRange);
        tournament.FinalsRatio.ShouldBe(5m);
    }
}
