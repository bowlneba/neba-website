using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests;

[UnitTest]
[Component("Api")]
public sealed class NoStorePreProcessorTests
{
    [Fact(DisplayName = "The pre-processor should tell caches not to keep the response")]
    public async Task PreProcessAsync_ShouldSetNoStore()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var context = new Mock<IPreProcessorContext<EmptyRequest>>(MockBehavior.Strict);
        context.SetupGet(c => c.HttpContext).Returns(httpContext);

        // Act
        await new NoStorePreProcessor<EmptyRequest>().PreProcessAsync(context.Object, TestContext.Current.CancellationToken);

        // Assert
        httpContext.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
    }
}
