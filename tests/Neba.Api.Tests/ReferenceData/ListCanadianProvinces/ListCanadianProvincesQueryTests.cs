using Neba.Api.ReferenceData.ListCanadianProvinces;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.ReferenceData.ListCanadianProvinces;

[UnitTest]
[Component("ReferenceData")]
public sealed class ListCanadianProvincesQueryTests
{
    [Fact(DisplayName = "Expiry should be 30 days")]
    public void Expiry_ShouldBe30Days()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Expiry.ShouldBe(TimeSpan.FromDays(30));
    }

    [Fact(DisplayName = "Cache key should be neba:reference-data:canadian-provinces:list")]
    public void Cache_Key_ShouldBeExpectedValue()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Cache.Key.ShouldBe("neba:reference-data:canadian-provinces:list");
    }

    [Fact(DisplayName = "Cache tags should contain neba:reference-data")]
    public void Cache_Tags_ShouldContainCategoryTag()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Cache.Tags.ShouldContain("neba:reference-data");
    }

    [Fact(DisplayName = "Cache tags should contain neba")]
    public void Cache_Tags_ShouldContainNebaTag()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Cache.Tags.ShouldContain("neba");
    }

    [Fact(DisplayName = "Cache tags should contain exactly 2 tags")]
    public void Cache_Tags_ShouldContainExactly2Tags()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Cache.Tags.Count.ShouldBe(2);
    }
}
