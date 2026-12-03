using Neba.Api.ReferenceData.ListCanadianProvinces;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.ReferenceData.ListCanadianProvinces;

[UnitTest]
[Component("ReferenceData")]
public sealed class ListCanadianProvincesQueryHandlerTests
{
    [Fact(DisplayName = "HandleAsync should return all 13 Canadian provinces and territories")]
    public async Task HandleAsync_ShouldReturnAll13Provinces()
    {
        // Arrange
        var handler = new ListCanadianProvincesQueryHandler();

        // Act
        var result = await handler.HandleAsync(new ListCanadianProvincesQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.Count.ShouldBe(13);
    }

    [Fact(DisplayName = "HandleAsync should map name and postal code correctly")]
    public async Task HandleAsync_ShouldMapNameAndCode_Correctly()
    {
        // Arrange
        var handler = new ListCanadianProvincesQueryHandler();

        // Act
        var result = await handler.HandleAsync(new ListCanadianProvincesQuery(), TestContext.Current.CancellationToken);

        // Assert
        var ontario = result.Single(province => province.Code == "ON");
        ontario.Name.ShouldBe("Ontario");
    }
}
