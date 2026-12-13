using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.TaxBandits;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxBanditsStatusTests
{
    [Theory(DisplayName = "Every spelling of a status should be read")]
    [InlineData("SUCCESS", "Matched", TestDisplayName = "Success")]
    [InlineData("Failed", "NotMatched", TestDisplayName = "Failed")]
    [InlineData("CANCELED", "Canceled", TestDisplayName = "Canceled")]
    [InlineData("Cancelled", "Canceled", TestDisplayName = "Cancelled")]
    [InlineData("ORDER_CREATED", "Pending", TestDisplayName = "Order created")]
    [InlineData("Order Created", "Pending", TestDisplayName = "Order created, title case")]
    [InlineData("UNDER_PROCESS", "Pending", TestDisplayName = "Under process")]
    [InlineData("SENT_TO_AGENCY", "Pending", TestDisplayName = "Sent to agency")]
    [InlineData("SOMETHING_NEW", "Unrecognized", TestDisplayName = "Unknown")]
    [InlineData(null, "Unrecognized", TestDisplayName = "Missing")]
    public void Map_ShouldRead(string? status, string expected)
    {
        // Arrange & Act
        var answer = TaxBanditsStatus.Map(status);

        // Assert
        answer.ShouldBe(Enum.Parse<TinAnswer>(expected));
    }
}
