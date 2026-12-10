using Neba.Api.Contacts.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class LeftOutRulesTests
{
    private static Country? CountryNamed(string? name)
        => name is null ? null : Country.FromName(name);

    [Theory(DisplayName = "ReasonsFor should list why a bowler is left out")]
    [InlineData(false, "United States", new string[0], TestDisplayName = "Living, US: none")]
    [InlineData(false, null, new string[0], TestDisplayName = "Living, no address: none")]
    [InlineData(false, "Canada", new[] { "outsideUnitedStates" }, TestDisplayName = "Living, Canada: outside the United States")]
    [InlineData(true, "United States", new[] { "deceased" }, TestDisplayName = "Deceased, US: deceased")]
    [InlineData(true, "Canada", new[] { "deceased", "outsideUnitedStates" }, TestDisplayName = "Deceased, Canada: both")]
    [InlineData(true, null, new[] { "deceased" }, TestDisplayName = "Deceased, no address: deceased")]
    public void ReasonsFor_ShouldListEveryReasonThatApplies(bool isDeceased, string? country, string[] expected)
    {
        // Arrange
        var bowlerCountry = CountryNamed(country);

        // Act
        var reasons = LeftOutRules.ReasonsFor(isDeceased, bowlerCountry);

        // Assert
        reasons.Select(r => r.Name).ShouldBe(expected);
    }

    [Theory(DisplayName = "IsLeftOut should be true exactly when ReasonsFor is not empty")]
    [InlineData(false, "United States", TestDisplayName = "Living, US")]
    [InlineData(false, null, TestDisplayName = "Living, no address")]
    [InlineData(false, "Canada", TestDisplayName = "Living, Canada")]
    [InlineData(true, "United States", TestDisplayName = "Deceased, US")]
    [InlineData(true, "Canada", TestDisplayName = "Deceased, Canada")]
    [InlineData(true, null, TestDisplayName = "Deceased, no address")]
    public void IsLeftOut_ShouldMatchReasonsFor(bool isDeceased, string? country)
    {
        // Arrange
        var bowlerCountry = CountryNamed(country);

        // Act
        var isLeftOut = LeftOutRules.IsLeftOut(isDeceased, bowlerCountry);

        // Assert
        isLeftOut.ShouldBe(LeftOutRules.ReasonsFor(isDeceased, bowlerCountry).Count > 0);
    }
}