using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Fines;

namespace Neba.Website.Tests.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class FineButtonTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private int _clicks;

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<FineButton> Render(string? reasonId = null)
        => _ctx.Render<FineButton>(parameters => parameters
            .Add(c => c.Text, "Mark paid")
            .Add(c => c.About, "Pell, Marcus, Improper shirt")
            .Add(c => c.ReasonId, reasonId)
            .Add(c => c.OnClick, () => _clicks++));

    [Fact(DisplayName = "A button that is on should click and name what it acts on")]
    public async Task Click_ShouldRaise_WhenOn()
    {
        // Arrange
        var cut = Render();

        // Act
        await cut.Find("button").ClickAsync();

        // Assert
        _clicks.ShouldBe(1);
        cut.Find(".sr-only").TextContent.ShouldBe(" Pell, Marcus, Improper shirt");
        cut.Find("button").HasAttribute("aria-disabled").ShouldBeFalse();
    }

    [Fact(DisplayName = "A button that is off should ignore the click and point at the reason")]
    public async Task Click_ShouldBeIgnored_WhenOff()
    {
        // Arrange
        var cut = Render("fine-reason");

        // Act
        await cut.Find("button").ClickAsync();

        // Assert
        _clicks.ShouldBe(0);
        var button = cut.Find("button");
        button.GetAttribute("aria-disabled").ShouldBe("true");
        button.GetAttribute("aria-describedby").ShouldBe("fine-reason");
        button.HasAttribute("disabled").ShouldBeFalse();
    }
}
