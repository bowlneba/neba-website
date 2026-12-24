using Bunit;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Fines;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.Website.Server.Management.Bowlers.Fines;

namespace Neba.Website.Tests.Management.Bowlers.Fines;

[UnitTest]
[Component("Website.Management.Fines")]
public sealed class FineTemplateModalTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private FineTemplateInput? _saved;

    public FineTemplateModalTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddLogging();
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<FineTemplateModal> Render()
        => _ctx.Render<FineTemplateModal>(parameters => parameters
            .Add(c => c.TakenNames, ["Conduct"])
            .Add(c => c.OnSaveAsync, input =>
            {
                _saved = input;
                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            })
            .Add(c => c.OnClose, () => { })
            .Add(c => c.OnReload, () => { }));

    private static async Task FillAsync(IRenderedComponent<FineTemplateModal> cut, string name, string description, string amount)
    {
        await cut.Find("#fine-name").InputAsync(new() { Value = name });
        await cut.Find("#fine-description").InputAsync(new() { Value = description });
        await cut.Find("#fine-default-amount").InputAsync(new() { Value = amount });
    }

    [Fact(DisplayName = "A complete fine should be saved with its text trimmed")]
    public async Task Save_ShouldSendTheFine()
    {
        // Arrange
        var cut = Render();
        await FillAsync(cut, "  Late  ", " Came late. ", "5");

        // Act
        await cut.Find(".fine-dialog-save").ClickAsync();

        // Assert
        _saved.ShouldNotBeNull();
        _saved.Name.ShouldBe("Late");
        _saved.Description.ShouldBe("Came late.");
        _saved.DefaultAmount.ShouldBe(5m);
    }

    [Fact(DisplayName = "Every field should be required")]
    public async Task Save_ShouldRequireEveryField()
    {
        // Arrange
        var cut = Render();

        // Act
        await cut.Find(".fine-dialog-save").ClickAsync();

        // Assert
        _saved.ShouldBeNull();
        cut.Find("#fine-name-problem").TextContent.ShouldBe("Enter a name.");
        cut.Find("#fine-description-problem").TextContent.ShouldBe("Enter a description.");
        cut.Find("#fine-default-amount-problem").TextContent.ShouldBe("Enter an amount, like 10.00.");
    }

    [Fact(DisplayName = "A name already in the list, in any case, should be refused before it is sent")]
    public async Task Save_ShouldRefuseATakenName()
    {
        // Arrange
        var cut = Render();
        await FillAsync(cut, "conduct", "Text.", "5");

        // Act
        await cut.Find(".fine-dialog-save").ClickAsync();

        // Assert
        _saved.ShouldBeNull();
        cut.Find("#fine-name-problem").TextContent.ShouldBe("The list already has a fine with this name.");
    }

    [Fact(DisplayName = "The fields should stop at the API's limits")]
    public void Fields_ShouldHaveTheLimits()
    {
        // Arrange

        // Act
        var cut = Render();

        // Assert
        cut.Find("#fine-name").GetAttribute("maxlength").ShouldBe($"{FineLimits.MaxNameLength}");
        cut.Find("#fine-description").GetAttribute("maxlength").ShouldBe($"{FineLimits.MaxDescriptionLength}");
    }
}