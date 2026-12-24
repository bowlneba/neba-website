using Bunit;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Fines;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.Website.Server.Tournaments.Portal.Fines;

namespace Neba.Website.Tests.Tournaments.Portal.Fines;

[UnitTest]
[Component("Website.Tournaments.Fines")]
public sealed class WaiveFineModalTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private string? _reason;

    public WaiveFineModalTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddLogging();
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<WaiveFineModal> Render()
        => _ctx.Render<WaiveFineModal>(parameters => parameters
            .Add(c => c.Fine, BowlerFineResponseFactory.Create())
            .Add(c => c.OnSaveAsync, reason =>
            {
                _reason = reason;
                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            })
            .Add(c => c.OnClose, () => { })
            .Add(c => c.OnReload, () => { }));

    [Theory(DisplayName = "A reason should be required")]
    [InlineData("", TestDisplayName = "empty")]
    [InlineData("   ", TestDisplayName = "spaces only")]
    public async Task Save_ShouldRequireAReason(string reason)
    {
        // Arrange
        var cut = Render();
        await cut.Find("#fine-waive-reason").InputAsync(new() { Value = reason });

        // Act
        await cut.Find(".fine-dialog-save").ClickAsync();

        // Assert
        _reason.ShouldBeNull();
        cut.Find("#fine-waive-reason-problem").TextContent.ShouldBe("Enter a reason.");
    }

    [Fact(DisplayName = "The reason should be sent trimmed")]
    public async Task Save_ShouldSendTheReasonTrimmed()
    {
        // Arrange
        var cut = Render();
        await cut.Find("#fine-waive-reason").InputAsync(new() { Value = "  Director's call  " });

        // Act
        await cut.Find(".fine-dialog-save").ClickAsync();

        // Assert
        _reason.ShouldBe("Director's call");
    }

    [Fact(DisplayName = "The reason should stop at the API's limit")]
    public void Reason_ShouldHaveTheLimit()
    {
        // Arrange

        // Act
        var cut = Render();

        // Assert
        cut.Find("#fine-waive-reason").GetAttribute("maxlength").ShouldBe($"{FineLimits.MaxNoteLength}");
    }
}