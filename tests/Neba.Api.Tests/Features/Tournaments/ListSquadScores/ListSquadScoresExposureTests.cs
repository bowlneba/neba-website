using Neba.Api.Contracts.Tournaments.ListSquadScores;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListSquadScores;

// Anyone can read this list, so a new field fails here until someone decides it is public.
[UnitTest]
[Component("Tournaments")]
public sealed class ListSquadScoresExposureTests
{
    [Theory(DisplayName = "A response type should expose exactly the agreed properties")]
    [InlineData(typeof(SquadScoresResponse), new[] { "Squads" }, TestDisplayName = "List")]
    [InlineData(typeof(SquadStandingsResponse), new[] { "Advancing", "CutScore", "DidNotFinish", "Entries", "Finished", "GamesPerSquad", "IsPartlyImported", "RowsAboveCut", "Spots", "SquadId", "StartsAt" }, TestDisplayName = "Squad")]
    [InlineData(typeof(SquadScoreRowResponse), new[] { "AdvancedInSquadId", "Advances", "BigBlockGames", "BowlerName", "Games", "HighGames", "OverUnder", "SideCutAbbreviation", "SideCutColor", "SideCutName", "Total" }, TestDisplayName = "Bowler")]
    public void ResponseType_ShouldExposeOnlyAgreedProperties(Type responseType, string[] expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(responseType);

        // Act
        var properties = responseType.GetProperties().Select(property => property.Name);

        // Assert
        properties.ShouldBe(expected, ignoreOrder: true);
    }
}