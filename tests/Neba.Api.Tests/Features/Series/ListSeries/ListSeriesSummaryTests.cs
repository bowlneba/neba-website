using Neba.Api.Contracts;
using Neba.Api.Contracts.Series.ListSeries;
using Neba.Api.Features.Series.ListSeries;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.ListSeries;

[UnitTest]
[Component("Series")]
public sealed class ListSeriesSummaryTests
{
    [Fact(DisplayName = "Constructor should set the Summary and a Description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new ListSeriesSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "Constructor should register the documented responses")]
    public void Constructor_ShouldRegisterExpectedResponses()
    {
        // Arrange & Act
        var summary = new ListSeriesSummary();

        // Assert
        summary.Responses.Keys.Order().ShouldBe([200]);
    }

    [Fact(DisplayName = "Constructor should give the 200 response an example with a Series that has a next Stage and one with a Champion")]
    public void Constructor_ShouldGiveTheOkResponseAnExample()
    {
        // Arrange & Act
        var summary = new ListSeriesSummary();

        // Assert
        var example = SummaryExamples.For(summary, 200).ShouldBeOfType<CollectionResponse<SeriesSummaryResponse>>();
        example.Items.ShouldAllBe(item => item.Id.Length == 26);
        example.Items.ShouldContain(item => item.NextStage != null && item.ChampionName == null);
        example.Items.ShouldContain(item => item.NextStage == null && item.ChampionName != null);
    }
}