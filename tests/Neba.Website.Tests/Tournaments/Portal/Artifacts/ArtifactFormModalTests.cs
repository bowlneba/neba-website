using Bunit;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.TestFactory.Uploads;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Artifacts;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.Artifacts;

[UnitTest]
[Component("Website.Tournaments.Artifacts")]
public sealed class ArtifactFormModalTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentArtifactsApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private ArtifactFormEntry? _saved;
    private bool _closed;

    public ArtifactFormModalTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.JSInterop.SetupModule("./Components/FileUpload.razor.js")
            .Setup<string?[]>("getPreviewUrls", _ => true).SetResult([]);
        _ctx.Services.AddLogging();
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _responses.Dispose();
    }

    private IRenderedComponent<ArtifactFormModal> Render(TournamentArtifactResponse? artifact = null, PortalSquad[]? squads = null)
        => _ctx.Render<ArtifactFormModal>(parameters => parameters
            .Add(c => c.Artifact, artifact)
            .Add(c => c.Squads, squads ?? [])
            .Add(c => c.OnSaveAsync, entry =>
            {
                _saved = entry;
                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            })
            .Add(c => c.OnClose, () => { _closed = true; })
            .Add(c => c.OnReload, () => { }));

    private static Task SaveAsync(IRenderedComponent<ArtifactFormModal> cut)
        => cut.Find(".fine-dialog-save").ClickAsync();

    private void SetupUpload(string path = TournamentArtifactFactory.ValidPath)
        => _api.Setup(x => x.UploadTournamentArtifactFileAsync(It.IsAny<StreamPart>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(UploadedFileResponseFactory.Create(
                container: TournamentArtifactFactory.ValidContainer, path: path, contentType: "application/pdf")));

    private static Task ChooseFileAsync(IRenderedComponent<ArtifactFormModal> cut)
        => cut.InvokeAsync(() => cut.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromBinary([1, 2, 3], "cut.pdf", contentType: "application/pdf")));

    [Fact(DisplayName = "A new upload should start as staff only")]
    public async Task Save_ShouldStartStaffOnly()
    {
        // Arrange
        SetupUpload();
        var cut = Render();
        await ChooseFileAsync(cut);
        await cut.WaitForAssertionAsync(() => cut.FindAll(".neba-file-upload-item-status--success").Count.ShouldBe(1));
        await cut.Find("#artifact-name").InputAsync(new() { Value = "  Cut sheet  " });

        // Act
        await SaveAsync(cut);

        // Assert
        _saved.ShouldNotBeNull();
        _saved.Artifact.Audience.ShouldBe(ArtifactAudienceValues.StaffOnly);
        _saved.Artifact.Category.ShouldBe(ArtifactCategoryValues.Results);
        _saved.Artifact.Name.ShouldBe("Cut sheet");
        _saved.Artifact.SquadId.ShouldBeNull();
        _saved.File!.Path.ShouldBe(TournamentArtifactFactory.ValidPath);
    }

    [Fact(DisplayName = "Saving with no file and no name should say what is missing")]
    public async Task Save_ShouldShowMessages_WhenFileAndNameAreMissing()
    {
        // Arrange
        var cut = Render();

        // Act
        await SaveAsync(cut);

        // Assert
        _saved.ShouldBeNull();
        cut.Find("#artifact-name-problem").TextContent.ShouldBe("Enter a name.");
        cut.FindAll(".validation-message").Select(message => message.TextContent).ShouldContain("Choose a file.");
    }

    [Fact(DisplayName = "Save should be off while the file uploads")]
    public async Task Save_ShouldBeOff_WhileUploading()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<Neba.Api.Contracts.Uploads.UploadedFileResponse>>();
        _api.Setup(x => x.UploadTournamentArtifactFileAsync(It.IsAny<StreamPart>(), It.IsAny<CancellationToken>()))
            .Returns(pending.Task);
        var cut = Render();

        // Act
        await ChooseFileAsync(cut);

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".fine-dialog-save").HasAttribute("disabled").ShouldBeTrue());
    }

    [Fact(DisplayName = "An edit should have no file field and start with the saved values")]
    public async Task Edit_ShouldStartWithSavedValues()
    {
        // Arrange
        var cut = Render(TournamentArtifactResponseFactory.Create(
            name: "USBC report", category: ArtifactCategoryNames.Usbc, audience: ArtifactAudienceNames.Public));

        // Act
        await SaveAsync(cut);

        // Assert
        cut.FindComponents<FileUpload>().ShouldBeEmpty();
        _saved.ShouldNotBeNull();
        _saved.File.ShouldBeNull();
        _saved.Artifact.Name.ShouldBe("USBC report");
        _saved.Artifact.Category.ShouldBe(ArtifactCategoryValues.Usbc);
        _saved.Artifact.Audience.ShouldBe(ArtifactAudienceValues.Public);
    }

    [Fact(DisplayName = "Closing a changed form should ask before discarding")]
    public async Task Cancel_ShouldWarn_WhenDirty()
    {
        // Arrange
        var cut = Render();
        await cut.Find("#artifact-name").InputAsync(new() { Value = "Cut sheet" });

        // Act
        await cut.FindAll("button").First(button => button.TextContent.Trim() == "Cancel").ClickAsync();

        // Assert
        _closed.ShouldBeFalse();
        cut.Markup.ShouldContain("Discard unsaved changes?");
    }

    [Fact(DisplayName = "A chosen squad should be saved with the upload")]
    public async Task Save_ShouldSendTheSquad_WhenOneIsChosen()
    {
        // Arrange
        SetupUpload();
        var squad = PortalSquad.ListFrom([SquadResponseFactory.Create()])[0];
        var cut = Render(squads: [squad]);
        await ChooseFileAsync(cut);
        await cut.WaitForAssertionAsync(() => cut.FindAll(".neba-file-upload-item-status--success").Count.ShouldBe(1));
        await cut.Find("#artifact-name").InputAsync(new() { Value = "Cut sheet" });
        await cut.Find("#artifact-squad").ChangeAsync(new() { Value = squad.Id });

        // Act
        await SaveAsync(cut);

        // Assert
        _saved!.Artifact.SquadId.ShouldBe(squad.Id);
    }

    [Fact(DisplayName = "An edit should keep the saved squad and the Financial category")]
    public async Task Edit_ShouldKeepSquadAndCategory_WhenSaved()
    {
        // Arrange
        var squad = PortalSquad.ListFrom([SquadResponseFactory.Create()])[0];
        var cut = Render(
            TournamentArtifactResponseFactory.Create(category: ArtifactCategoryNames.Financial, squadId: squad.Id), [squad]);

        // Act
        await SaveAsync(cut);

        // Assert
        _saved!.Artifact.SquadId.ShouldBe(squad.Id);
        _saved.Artifact.Category.ShouldBe(ArtifactCategoryValues.Financial);
    }

    [Fact(DisplayName = "Removing the uploaded file should ask for a file again")]
    public async Task Save_ShouldAskForAFile_WhenTheUploadWasRemoved()
    {
        // Arrange
        SetupUpload();
        var cut = Render();
        await ChooseFileAsync(cut);
        await cut.WaitForAssertionAsync(() => cut.FindAll(".neba-file-upload-item-status--success").Count.ShouldBe(1));
        await cut.Find("#artifact-name").InputAsync(new() { Value = "Cut sheet" });
        await cut.Find(".neba-file-upload-remove").ClickAsync();

        // Act
        await SaveAsync(cut);

        // Assert
        _saved.ShouldBeNull();
        cut.FindAll(".validation-message").Select(message => message.TextContent).ShouldContain("Choose a file.");
    }
}