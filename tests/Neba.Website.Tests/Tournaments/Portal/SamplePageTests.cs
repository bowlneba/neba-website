using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Samples;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.SamplePages")]
public sealed class SamplePageTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Theory(DisplayName = "A sample page should be headed with its name and say that it is a sample")]
    [InlineData(typeof(FinalsSample), "Finals", TestDisplayName = "Finals")]
    [InlineData(typeof(FinesSample), "Fines", TestDisplayName = "Fines")]
    [InlineData(typeof(LanePatternSample), "Lane Pattern", TestDisplayName = "Lane pattern")]
    [InlineData(typeof(ReportsSample), "Reports", TestDisplayName = "Reports")]
    public void Render_ShouldSayItIsSample_WhenPageOpens(Type page, string heading)
    {
        // Arrange
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        // Act
        var cut = _ctx.Render<DynamicComponent>(parameters => parameters
            .Add(component => component.Type, page)
            .Add(component => component.Parameters, new Dictionary<string, object> { ["Id"] = TournamentDetailResponseFactory.ValidId }));

        // Assert
        cut.Find("h1").TextContent.ShouldBe(heading);
        cut.Markup.ShouldContain("Sample page.");
    }
}
