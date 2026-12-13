using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class TinStatusLabelTests
{
    [Theory(DisplayName = "A bowler with no profile should be No SSN or Unverified")]
    [InlineData(false, TinStatusValues.NoSsn, TestDisplayName = "No SSN on file")]
    [InlineData(true, TinStatusValues.Unverified, TestDisplayName = "SSN on file")]
    public void For_ShouldLabel_WhenNoProfile(bool hasSsn, string expected)
    {
        // Arrange & Act
        var label = TinStatusLabel.For(profile: null, hasSsn);

        // Assert
        label.ShouldBe(expected);
    }

    [Fact(DisplayName = "A software-owned profile with no SSN should be No SSN")]
    public void For_ShouldBeNoSsn_WhenSoftwareOwnedWithoutSsn()
    {
        // Arrange
        var profile = BowlerTaxProfileFactory.CreateFailed();

        // Act
        var label = TinStatusLabel.For(profile, hasSsn: false);

        // Assert
        label.ShouldBe(TinStatusValues.NoSsn);
    }

    [Theory(DisplayName = "Otherwise the profile's status should show")]
    [InlineData(true, false, TinStatusValues.Verified, TestDisplayName = "Verified without an SSN")]
    [InlineData(false, true, TinStatusValues.Failed, TestDisplayName = "Failed with an SSN")]
    public void For_ShouldShowStatus(bool websiteOwned, bool hasSsn, string expected)
    {
        // Arrange
        var profile = websiteOwned ? BowlerTaxProfileFactory.CreateWebsiteOwned() : BowlerTaxProfileFactory.CreateFailed();

        // Act
        var label = TinStatusLabel.For(profile, hasSsn);

        // Assert
        label.ShouldBe(expected);
    }
}