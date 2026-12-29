using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListTournamentArtifacts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListTournamentArtifacts;

[UnitTest]
[Component("Tournaments")]
public sealed class ListTournamentArtifactsQueryTests
{
    [Fact(DisplayName = "Cache should be keyed by the tournament and carry its tag")]
    public void Cache_ShouldUseTheTournamentKeyAndTags()
    {
        // Arrange
        var id = new TournamentId(TournamentArtifactIds.ValidTournamentId);

        // Act
        var cache = new ListTournamentArtifactsQuery { TournamentId = id }.Cache;

        // Assert
        cache.Key.ShouldBe($"neba:tournaments:{id}:artifacts");
        cache.Tags.ShouldBe(["neba", "neba:tournaments", $"neba:tournaments:{id}"]);
    }
}
