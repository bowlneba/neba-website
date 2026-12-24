using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Bowlers.Fines;

namespace Neba.Website.Tests.Management.Bowlers.Fines;

[UnitTest]
[Component("Website.Management.Fines")]
public sealed class FineListQueryTests
{
    [Fact(DisplayName = "An empty address should be the current year, all statuses, page 1")]
    public void Parse_ShouldUseDefaults()
    {
        // Arrange

        // Act
        var query = FineListQuery.Parse(null, null, null, 2028);

        // Assert
        query.ShouldBe(new FineListQuery { CurrentYear = 2028, Year = 2028 });
        query.ToHref().ShouldBe("/management/fines");
        query.IsEveryYear.ShouldBeFalse();
        query.Years.ShouldBe([2028, 2027, 2026]);
    }

    [Fact(DisplayName = "A full address should be read and written back")]
    public void Parse_ShouldRoundTrip()
    {
        // Arrange

        // Act
        var query = FineListQuery.Parse("2027", "Paid", "3", 2028);

        // Assert
        query.ToHref().ShouldBe("/management/fines?status=Paid&year=2027&page=3");
    }

    [Theory(DisplayName = "A value that cannot be used should fall back")]
    [InlineData("2025", "Owed", "0", TestDisplayName = "before the first year")]
    [InlineData("2029", "unpaid", "-1", TestDisplayName = "after this year")]
    [InlineData("abc", "", "x", TestDisplayName = "not numbers")]
    public void Parse_ShouldFallBack(string year, string status, string page)
    {
        // Arrange

        // Act
        var query = FineListQuery.Parse(year, status, page, 2028);

        // Assert
        query.ShouldBe(new FineListQuery { CurrentYear = 2028, Year = 2028 });
    }

    [Fact(DisplayName = "Unpaid should show every year")]
    public void IsEveryYear_ShouldBeTrue_ForUnpaid()
    {
        // Arrange

        // Act
        var query = FineListQuery.Parse(null, "Unpaid", null, 2028);

        // Assert
        query.IsEveryYear.ShouldBeTrue();
    }
}
