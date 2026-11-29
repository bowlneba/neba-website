using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class SeriesPointsListPickerTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private static SeriesTournamentOption Option(string id, int month, int day)
        => new(id, id, new DateOnly(2025, month, day), new DateOnly(2025, month, day), 1);

    private static readonly IReadOnlyList<SeriesTournamentOption> Season =
        [Option("early", 5, 1), Option("last", 6, 1), Option("later", 7, 1), Option("survivor", 8, 1), Option("after", 9, 1)];

    private IRenderedComponent<SeriesPointsListPicker> Render(SeriesFormModel model, bool canChange = true)
        => _ctx.Render<SeriesPointsListPicker>(p => p
            .Add(x => x.Model, model)
            .Add(x => x.Tournaments, Season)
            .Add(x => x.StageOptions, Season)
            .Add(x => x.CanChange, canChange)
            .Add(x => x.OnChanged, () => { }));

    private static SeriesFormModel Model(string? chosen = null)
    {
        var model = new SeriesFormModel { PointsListTournamentId = chosen };
        model.Stages.Add(new SeriesStageRowModel { Kind = "Qualifying", TournamentId = "last" });
        model.Stages.Add(new SeriesStageRowModel { Kind = "Survivor", TournamentId = "survivor" });

        return model;
    }

    [Fact(DisplayName = "Should list only tournaments from the last Qualifying tournament up to the first Survivor Round")]
    public void Choices_ShouldBeTheValidTournaments()
    {
        // Arrange & Act
        var cut = Render(Model());

        // Assert
        cut.FindAll("option").Select(o => o.GetAttribute("value")).ShouldBe(["", "last", "later"]);
    }

    [Fact(DisplayName = "Should keep a stored choice that is no longer valid, so a save does not drop it")]
    public void Choices_ShouldKeepTheStoredChoice()
    {
        // Arrange & Act
        var cut = Render(Model("early"));

        // Assert
        cut.FindAll("option").Select(o => o.GetAttribute("value")).ShouldContain("early");
    }

    [Fact(DisplayName = "Should set the model from the choice and clear it for the blank choice")]
    public void Change_ShouldSetTheModel()
    {
        // Arrange
        var model = Model();
        var cut = Render(model);

        // Act
        cut.Find("select").Change("later");
        var chosen = model.PointsListTournamentId;
        cut.Find("select").Change(string.Empty);

        // Assert
        chosen.ShouldBe("later");
        model.PointsListTournamentId.ShouldBeNull();
    }

    [Fact(DisplayName = "Should disable the picker once the date is fixed")]
    public void Picker_ShouldBeDisabled_WhenItCannotChange()
    {
        // Arrange & Act
        var cut = Render(Model(), canChange: false);

        // Assert
        cut.Find("select").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "Should stay visible with the saved choice and its errors after every Qualifying row is removed")]
    public void Picker_ShouldStayVisible_WhenAChoiceIsSetWithNoQualifying()
    {
        // Arrange
        var model = new SeriesFormModel { PointsListTournamentId = "later" };
        model.PointsListErrors.Add("A Series with no Qualifying tournament has no point list.");

        // Act
        var cut = Render(model);

        // Assert
        cut.FindAll("option").Select(o => o.GetAttribute("value")).ShouldBe(["", "later"]);
        cut.Markup.ShouldContain("A Series with no Qualifying tournament has no point list.");
    }

    [Fact(DisplayName = "Should render nothing until there is a Qualifying tournament")]
    public void Picker_ShouldBeAbsent_WithNoQualifying()
    {
        // Arrange & Act
        var cut = Render(new SeriesFormModel());

        // Assert
        cut.Markup.Trim().ShouldBeEmpty();
    }
}