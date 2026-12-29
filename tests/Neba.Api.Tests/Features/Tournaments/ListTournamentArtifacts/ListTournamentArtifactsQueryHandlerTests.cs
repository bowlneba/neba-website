using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListTournamentArtifacts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListTournamentArtifacts;

[IntegrationTest]
[Component("Tournaments")]
public sealed class ListTournamentArtifactsQueryHandlerTests(AppDbContextFixture fixture)
    : TournamentArtifactDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    [Fact(DisplayName = "HandleAsync should list the tournament's artifacts newest first")]
    public async Task HandleAsync_ShouldListNewestFirst()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var older = TournamentArtifactFactory.Create(tournament.Id, name: "Older",
            addedAtUtc: TournamentArtifactFactory.ValidAddedAtUtc);
        var newer = TournamentArtifactFactory.Create(tournament.Id, name: "Newer", audience: ArtifactAudience.StaffOnly,
            file: TournamentArtifactFactory.CreateFile(path: "uploads/tournaments/artifacts/newer.pdf"),
            addedAtUtc: TournamentArtifactFactory.ValidAddedAtUtc.AddDays(1));
        await SaveAsync(older, newer);

        // Act
        var result = await new ListTournamentArtifactsQueryHandler(DbContext).HandleAsync(
            new ListTournamentArtifactsQuery { TournamentId = tournament.Id }, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Select(artifact => artifact.Name).ShouldBe(["Newer", "Older"]);
        result.Value.First().Audience.ShouldBe("StaffOnly");
    }

    [Fact(DisplayName = "HandleAsync should answer not found for a missing tournament")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await new ListTournamentArtifactsQueryHandler(DbContext).HandleAsync(
            new ListTournamentArtifactsQuery { TournamentId = id }, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.TournamentNotFound(id));
    }

    [Fact(DisplayName = "HandleAsync should carry every field to the caller")]
    public async Task HandleAsync_ShouldMapEveryField()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var squadId = tournament.Squads.First().Id;
        var artifact = TournamentArtifactFactory.Create(tournament.Id, category: ArtifactCategory.Financial,
            audience: ArtifactAudience.StaffOnly, squadId: squadId,
            file: TournamentArtifactFactory.CreateFile(sizeInBytes: 4096));
        await SaveAsync(artifact);

        // Act
        var result = await new ListTournamentArtifactsQueryHandler(DbContext).HandleAsync(
            new ListTournamentArtifactsQuery { TournamentId = tournament.Id }, TestContext.Current.CancellationToken);

        // Assert
        result.Value.ShouldHaveSingleItem().ShouldBe(TournamentArtifactDtoFactory.Create(
            id: artifact.Id.ToString(), category: "Financial", audience: "StaffOnly", sizeInBytes: 4096,
            squadId: squadId.ToString()));
    }
}