using Neba.Api.Features.Series.ReplaceFinalist;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.ReplaceFinalist;

[UnitTest]
[Component("Series")]
public sealed class ReplaceFinalistRequestValidatorTests
{
    private const string First = "01000000000000000000000001";
    private const string Second = "01000000000000000000000002";

    [Theory(DisplayName = "Validate should require two different 26-character bowler ids and a Version of zero or more")]
    [InlineData(First, Second, 0, null, TestDisplayName = "valid")]
    [InlineData("", Second, 0, "ReplaceFinalistRequest.OutgoingBowlerIdRequired", TestDisplayName = "no outgoing bowler")]
    [InlineData(First, "short", 0, "ReplaceFinalistRequest.IncomingBowlerIdInvalidLength", TestDisplayName = "short incoming id")]
    [InlineData(First, First, 0, "ReplaceFinalistRequest.SameBowler", TestDisplayName = "the same bowler twice")]
    [InlineData(First, Second, -1, "ReplaceFinalistRequest.VersionInvalid", TestDisplayName = "negative Version")]
    public async Task Validate_ShouldCheckRequest(string outgoing, string incoming, int version, string? code)
    {
        // Arrange
        var request = ReplaceFinalistRequestFactory.Create(
            replacement: ReplaceFinalistInputFactory.Create(version, outgoing, incoming));

        // Act
        var result = await new ReplaceFinalistRequestValidator().ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        if (code is null)
        {
            result.Errors.ShouldBeEmpty();
        }
        else
        {
            result.Errors.ShouldContain(e => e.ErrorCode == code);
        }
    }
}
