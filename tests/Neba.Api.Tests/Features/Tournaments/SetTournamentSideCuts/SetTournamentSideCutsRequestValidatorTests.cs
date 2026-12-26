using FluentValidation.TestHelper;

using Neba.Api.Contracts.Tournaments.SetTournamentSideCuts;
using Neba.Api.Features.Tournaments.SetTournamentSideCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SetTournamentSideCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class SetTournamentSideCutsRequestValidatorTests
{
    private const string NotAUlid = "!!!!!!!!!!!!!!!!!!!!!!!!!!";

    private readonly SetTournamentSideCutsRequestValidator _validator = new();

    [Fact(DisplayName = "An empty list is valid")]
    public void Validate_ShouldAllowEmptyList()
    {
        // Arrange
        var request = SetTournamentSideCutsRequestFactory.Create(sideCuts: []);

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Each entry's ID, priority and ratio are checked")]
    [InlineData(null, 1, 1, true, TestDisplayName = "Lowest values")]
    [InlineData(null, 100, 100, true, TestDisplayName = "Highest values")]
    [InlineData(null, 0, 7, false, TestDisplayName = "Priority 0")]
    [InlineData(null, 101, 7, false, TestDisplayName = "Priority 101")]
    [InlineData(null, 1, 0, false, TestDisplayName = "Ratio 0")]
    [InlineData(null, 1, 101, false, TestDisplayName = "Ratio 101")]
    [InlineData("", 1, 7, false, TestDisplayName = "No side cut ID")]
    [InlineData(NotAUlid, 1, 7, false, TestDisplayName = "26 characters that are not a ULID")]
    public void Validate_ShouldCheckEntries(string? sideCutId, int priority, int ratio, bool valid)
    {
        // Arrange
        var request = SetTournamentSideCutsRequestFactory.Create(
            sideCuts: [SetTournamentSideCutInputFactory.Create(sideCutId, priority, ratio)]);

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.IsValid.ShouldBe(valid);
    }

    [Fact(DisplayName = "A tournament ID that is not a ULID is refused")]
    public void Validate_ShouldRefuseBadTournamentId()
    {
        // Arrange
        var request = SetTournamentSideCutsRequestFactory.Create(id: NotAUlid);

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Id);
    }

#nullable disable
    [Fact(DisplayName = "A null list is refused")]
    public void Validate_ShouldRefuseNullList()
    {
        // Arrange
        var request = new SetTournamentSideCutsRequest
        {
            Id = SetTournamentSideCutsRequestFactory.ValidTournamentId,
            SideCuts = null
        };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.SideCuts);
    }
#nullable enable

#nullable disable
    [Fact(DisplayName = "A null entry is refused")]
    public void Validate_ShouldRefuseNullEntry()
    {
        // Arrange
        var request = SetTournamentSideCutsRequestFactory.Create(sideCuts: [null]);

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
    }
#nullable enable

    [Fact(DisplayName = "More than twenty entries are refused")]
    public void Validate_ShouldRefuseTooMany()
    {
        // Arrange
        var request = SetTournamentSideCutsRequestFactory.Create(
            sideCuts: SetTournamentSideCutInputFactory.Bogus(21));

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
    }
}