using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Lineage;

namespace Neba.Website.Tests.Tournaments.Portal.Lineage;

[UnitTest]
[Component("Website.Tournaments.Portal.LineageOfficial")]
public sealed class LineageOfficialTests : IDisposable
{
    private const string TournamentId = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<LineageOfficial> Render(string? artifactId, bool differs)
    {
        var official = LineageResponseFactory.Official(artifactId: artifactId);

        return _ctx.Render<LineageOfficial>(parameters => parameters
            .Add(c => c.TournamentId, TournamentId)
            .Add(c => c.Official, official)
            .Add(c => c.Lineage, LineageResponseFactory.Create(official: official, officialDiffers: differs)));
    }

    [Fact(DisplayName = "A made statement should show its figures and link to its PDF")]
    public void Render_ShouldLinkPdf_WhenItHasAFile()
    {
        // Arrange
        // Act
        var cut = Render(LineageResponseFactory.ValidArtifactId, differs: false);

        // Assert
        cut.Find("strong").TextContent.ShouldBe("$1,910.00");
        cut.Find("a").GetAttribute("href")
            .ShouldBe($"/tournaments/{TournamentId}/artifacts/{LineageResponseFactory.ValidArtifactId}/file");
        cut.FindAll(".ln-differs").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Loaded figures with no file should have no link")]
    public void Render_ShouldHaveNoLink_WhenItHasNoFile()
    {
        // Arrange
        // Act
        var cut = Render(artifactId: null, differs: false);

        // Assert
        cut.FindAll("a").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Figures that have changed should ask for it to be made again")]
    public void Render_ShouldSayItDiffers_WhenFiguresChanged()
    {
        // Arrange
        // Act
        var cut = Render(LineageResponseFactory.ValidArtifactId, differs: true);

        // Assert
        cut.Find(".ln-differs").TextContent.ShouldContain("Make it official again");
    }
}
