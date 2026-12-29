using Bunit;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Tests.Tournaments.Detail;

[UnitTest]
[Component("Website.Tournaments.Artifacts")]
public sealed class TournamentFilesTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TournamentFiles> Render(bool hasFailed = false, params TournamentArtifactResponse[] files)
        => _ctx.Render<TournamentFiles>(parameters => parameters
            .Add(c => c.TournamentId, TournamentArtifactIds.ValidTournamentId)
            .Add(c => c.PublicFiles, files)
            .Add(c => c.HasFailed, hasFailed));

    [Fact(DisplayName = "Files should be grouped by category, Results first, and link to the file")]
    public void Render_ShouldGroupByCategory()
    {
        // Arrange
        var usbc = TournamentArtifactResponseFactory.Create(id: "two", name: "USBC report", category: ArtifactCategoryNames.Usbc);
        var results = TournamentArtifactResponseFactory.Create(id: "one", name: "Cut sheet");

        // Act
        var cut = Render(false, usbc, results);

        // Assert
        cut.FindAll(".td-files__category").Select(heading => heading.TextContent).ShouldBe(["Results", "USBC"]);
        var link = cut.FindAll("a.td-files__tile")[0];
        link.GetAttribute("href").ShouldEndWith("/artifacts/one/file");
        link.QuerySelector(".td-files__meta")!.TextContent.ShouldBe("PDF, 312 KB");
        cut.Find("details").HasAttribute("open").ShouldBeTrue();
    }

    [Fact(DisplayName = "Nothing should show when there are no files")]
    public void Render_ShouldBeEmpty_WhenThereAreNoFiles()
    {
        // Arrange

        // Act
        var cut = Render();

        // Assert
        cut.Markup.Trim().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed load should say so")]
    public void Render_ShouldSaySo_WhenTheLoadFailed()
    {
        // Arrange

        // Act
        var cut = Render(hasFailed: true);

        // Assert
        cut.Find("[role=alert]").TextContent.ShouldBe("Files could not be loaded.");
    }
}
