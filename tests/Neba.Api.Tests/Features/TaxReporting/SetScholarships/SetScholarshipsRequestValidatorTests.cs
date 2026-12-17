using FluentValidation.TestHelper;

using Neba.Api.Contracts.TaxReporting.SetScholarships;
using Neba.Api.Features.TaxReporting.SetScholarships;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.SetScholarships;

[UnitTest]
[Component("TaxReporting")]
public sealed class SetScholarshipsRequestValidatorTests
{
    private const string BowlerId = "01JSTX1234567890ABCDEFGHJK";
    private const string TournamentId = "01JSTX1234567890ABCDEFGHJM";

    private static ScholarshipMarkInput Mark(string tournamentId = TournamentId)
        => new() { TournamentId = tournamentId, IsScholarship = true };

    private static TestValidationResult<SetScholarshipsRequest> Validate(
        IReadOnlyCollection<ScholarshipMarkInput> marks, int year = 2026, string bowlerId = BowlerId)
        => new SetScholarshipsRequestValidator().TestValidate(new SetScholarshipsRequest
        {
            Year = year,
            BowlerId = bowlerId,
            Scholarships = new SetScholarshipsInput { Marks = marks }
        });

    [Fact(DisplayName = "A well formed request should pass")]
    public void Validate_ShouldPass()
    {
        // Arrange & Act
        var result = Validate([Mark()]);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "A bad year or bowler id should be refused")]
    [InlineData(1, BowlerId, TestDisplayName = "Year")]
    [InlineData(2026, "IIIIIIIIIIIIIIIIIIIIIIIIII", TestDisplayName = "Bowler id")]
    public void Validate_ShouldRefuseRoute(int year, string bowlerId)
    {
        // Arrange & Act
        var result = Validate([Mark()], year, bowlerId);

        // Assert
        result.IsValid.ShouldBeFalse();
    }

    [Fact(DisplayName = "Missing changes should be refused")]
    public void Validate_ShouldRefuseMissingInput()
    {
        // Arrange
        var request = new SetScholarshipsRequest { Year = 2026, BowlerId = BowlerId, Scholarships = null! };

        // Act
        var result = new SetScholarshipsRequestValidator().TestValidate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "SetScholarshipsRequest.ScholarshipsRequired");
    }

    [Fact(DisplayName = "An empty list should be refused")]
    public void Validate_ShouldRefuseEmptyList()
    {
        // Arrange & Act
        var result = Validate([]);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("SetScholarshipsRequest.MarksRequired");
    }

    [Fact(DisplayName = "A null change should be refused, not thrown on")]
    public void Validate_ShouldRefuseNullMark()
    {
        // Arrange & Act
        var result = Validate([Mark(), null!]);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("SetScholarshipsRequest.MarkRequired");
    }

    [Fact(DisplayName = "A tournament named twice should be refused, whatever its case")]
    public void Validate_ShouldRefuseRepeat()
    {
        // Arrange & Act
#pragma warning disable CA1308 // The point is a second spelling of one id.
        var result = Validate([Mark(), Mark(TournamentId.ToLowerInvariant())]);
#pragma warning restore CA1308

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("SetScholarshipsRequest.TournamentRepeated");
    }

    [Theory(DisplayName = "A tournament id that is not a ULID should be refused")]
    [InlineData("nope", TestDisplayName = "Short")]
    [InlineData("IIIIIIIIIIIIIIIIIIIIIIIIII", TestDisplayName = "26 wrong characters")]
    public void Validate_ShouldRefuseTournamentId(string tournamentId)
    {
        // Arrange & Act
        var result = Validate([Mark(tournamentId)]);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("SetScholarshipsRequest.TournamentIdInvalid");
    }
}
