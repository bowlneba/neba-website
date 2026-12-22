using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Components;

namespace Neba.Website.Tests.Components;

[UnitTest]
[Component("Website.Components.SortableHeader")]
public sealed class SortableHeaderTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Theory(DisplayName = "The header should say its sort state")]
    [InlineData(false, false, "none", TestDisplayName = "not sorted")]
    [InlineData(true, false, "ascending", TestDisplayName = "ascending")]
    [InlineData(true, true, "descending", TestDisplayName = "descending")]
    public void Render_ShouldSetAriaSort(bool isActive, bool descending, string expected)
    {
        // Arrange
        // Act
        var cut = _ctx.Render<SortableHeader>(p => p
            .Add(c => c.Text, "Name")
            .Add(c => c.IsActive, isActive)
            .Add(c => c.Descending, descending)
            .Add(c => c.OnSort, () => { }));

        // Assert
        cut.Find("th").GetAttribute("aria-sort").ShouldBe(expected);
    }

    [Fact(DisplayName = "Clicking should raise the sort")]
    public async Task Click_ShouldRaiseOnSort()
    {
        // Arrange
        var raised = 0;
        var cut = _ctx.Render<SortableHeader>(p => p
            .Add(c => c.Text, "Name")
            .Add(c => c.OnSort, () => raised++));

        // Act
        await cut.Find("button").ClickAsync();

        // Assert
        raised.ShouldBe(1);
    }
}
