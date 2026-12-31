using System.Globalization;

using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.Api.Features.Tournaments.SetLineageAmounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SetLineageAmounts;

[UnitTest]
[Component("Tournaments")]
public sealed class SetLineageAmountsRequestValidatorTests
{
    private static bool IsValid(SetLineageAmountsRequest request)
        => new SetLineageAmountsRequestValidator().Validate(request).IsValid;

    private static decimal? Amount(string? text)
        => text is null ? null : decimal.Parse(text, CultureInfo.InvariantCulture);

    [Theory(DisplayName = "Validate should check each amount")]
    [InlineData("3.50", "50", 14, true, TestDisplayName = "good")]
    [InlineData(null, null, null, true, TestDisplayName = "all cleared")]
    [InlineData("99.99", "9999.99", 999, true, TestDisplayName = "largest")]
    [InlineData("0", "50", null, false, TestDisplayName = "rate of zero")]
    [InlineData("100", "50", null, false, TestDisplayName = "rate too large")]
    [InlineData("3.505", "50", null, false, TestDisplayName = "rate in part cents")]
    [InlineData("3", "-1", null, false, TestDisplayName = "negative donation")]
    [InlineData("3", "10000", null, false, TestDisplayName = "donation too large")]
    [InlineData("3", "0.005", null, false, TestDisplayName = "donation in part cents")]
    [InlineData("3", "50", -1, false, TestDisplayName = "negative finals games")]
    [InlineData("3", "50", 1000, false, TestDisplayName = "too many finals games")]
    public void Validate_ShouldCheckAmounts(string? rate, string? donation, int? finals, bool expected)
    {
        // Arrange
        var request = SetLineageAmountsRequestFactory.Create(
            lineageRate: Amount(rate), trophyDonation: Amount(donation), typedFinalsGames: finals);

        // Act
        var result = IsValid(request);

        // Assert
        result.ShouldBe(expected);
    }

#nullable disable
    [Fact(DisplayName = "Validate should require the amounts and a ULID tournament ID")]
    public void Validate_ShouldFail_WhenAmountsOrIdAreMissing()
    {
        // Arrange
        var noAmounts = SetLineageAmountsRequestFactory.Create() with { Amounts = null };
        var badId = SetLineageAmountsRequestFactory.Create(tournamentId: "abc");

        // Act
        var first = IsValid(noAmounts);
        var second = IsValid(badId);

        // Assert
        first.ShouldBeFalse();
        second.ShouldBeFalse();
    }
#nullable enable
}
