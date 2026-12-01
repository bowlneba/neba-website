using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementNoAccess")]
public sealed class ManagementNoAccessTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public ManagementNoAccessTests() => _ctx.AddAuthorization().SetAuthorized("staff@example.com");

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<ManagementNoAccess> Render(int originalStatusCode)
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IStatusCodeReExecuteFeature>(new StubReExecuteFeature(originalStatusCode));

        return _ctx.Render<ManagementNoAccess>(parameters => parameters.AddCascadingValue<HttpContext>(context));
    }

    [Theory(DisplayName = "Should say there is no access in place of a refused or missing page")]
    [InlineData(StatusCodes.Status403Forbidden, TestDisplayName = "Forbidden")]
    [InlineData(StatusCodes.Status404NotFound, TestDisplayName = "Not found")]
    public void Render_ShouldSayNoAccess_WhenPageIsRefusedOrMissing(int statusCode)
    {
        // Arrange
        // Act
        var cut = Render(statusCode);

        // Assert
        cut.FindAll(".no-access").Count.ShouldBe(1);
    }

    [Theory(DisplayName = "Should not read as a refusal for any other error status")]
    [InlineData(StatusCodes.Status400BadRequest, TestDisplayName = "Bad request")]
    [InlineData(StatusCodes.Status500InternalServerError, TestDisplayName = "Server error")]
    public void Render_ShouldSaySomethingWentWrong_WhenStatusIsAnotherError(int statusCode)
    {
        // Arrange
        // Act
        var cut = Render(statusCode);

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Something went wrong");
        cut.FindAll(".no-access").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should say there is no access when opened at its own address")]
    public void Render_ShouldSayNoAccess_WhenNotShownInPlaceOfAnother()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<ManagementNoAccess>();

        // Assert
        cut.FindAll(".no-access").Count.ShouldBe(1);
    }

    private sealed class StubReExecuteFeature(int originalStatusCode) : IStatusCodeReExecuteFeature
    {
        public int OriginalStatusCode => originalStatusCode;
        public string OriginalPath { get; set; } = "/management/addresses";
        public string OriginalPathBase { get; set; } = "";
        public string? OriginalQueryString { get; set; }
    }
}