using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Tests.Tournaments.Detail;

[UnitTest]
[Component("Website.Tournaments.Detail")]
public sealed class TournamentSidePrizeFundMappingTests
{
    [Fact(DisplayName = "ToViewModel should order places and winners and keep the money sources")]
    public void ToViewModel_ShouldMapFund()
    {
        // Arrange
        var response = TournamentSidePrizeFundResponseFactory.Create(
            winners:
            [
                TournamentSidePrizeFundWinnerResponseFactory.Create(name: "Second Bowler", place: 2),
                TournamentSidePrizeFundWinnerResponseFactory.Create(name: "First Bowler", place: 1)
            ]) with
        {
            Places =
            [
                SidePrizeFundPlaceResponseFactory.Create(place: 2, amount: 200m),
                SidePrizeFundPlaceResponseFactory.Create(place: 1, amount: 400m)
            ]
        };

        // Act
        var result = response.ToViewModel(new DateOnly(2026, 10, 3), new DateOnly(2026, 10, 4));

        // Assert
        result.Places.ShouldBe([400m, 200m]);
        result.Winners.Select(w => w.BowlerName).ShouldBe(["First Bowler", "Second Bowler"]);
        result.Total.ShouldBe(response.Total);
        result.Sentence.ShouldContain("October");
        result.Sources.ShouldHaveSingleItem().Amount.ShouldBe(response.Sources.Single().Amount);
    }

    [Fact(DisplayName = "ToViewModel should add side prize fund money to the added money and NEBA's fund money to NEBA's")]
    public void ToViewModel_ShouldCountFundMoneyAsAddedMoney()
    {
        // Arrange
        var response = TournamentDetailResponseFactory.Create(
            addedMoney: 1500m,
            nebaAddedMoney: 0m,
            sidePrizeFunds:
            [
                TournamentSidePrizeFundResponseFactory.Create(sources:
                [
                    TournamentSidePrizeFundSourceResponseFactory.Create("Island Bowling Supply", "island", amount: 1250m),
                    TournamentSidePrizeFundSourceResponseFactory.Create("NEBA", amount: 100m) with { SponsorSlug = null }
                ])
            ]);

        // Act
        var model = response.ToViewModel();

        // Assert
        model.AddedMoney.ShouldBe(2850m);
        model.NebaAddedMoney.ShouldBe(100m);
    }

    [Fact(DisplayName = "ToViewModel should leave added money alone when no fund has money")]
    public void ToViewModel_ShouldKeepAddedMoney_WhenNoFundMoney()
    {
        // Arrange
        var response = TournamentDetailResponseFactory.Create(addedMoney: null, sidePrizeFunds: []);

        // Act
        var model = response.ToViewModel();

        // Assert
        model.AddedMoney.ShouldBeNull();
    }
}
