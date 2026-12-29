using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EditTournamentArtifact;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.EditTournamentArtifact;

[IntegrationTest]
[Component("Tournaments")]
public sealed class EditTournamentArtifactCommandHandlerTests(AppDbContextFixture fixture)
    : TournamentArtifactDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    private readonly ServiceProvider _services = CreateServices();

    private static ServiceProvider CreateServices()
    {
        var services = new ServiceCollection();
        services.AddFusionCache();
        return services.BuildServiceProvider();
    }

    public override async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await base.DisposeAsync();
    }

    private Task<ErrorOr<Updated>> EditAsync(TournamentId tournamentId, TournamentArtifactId artifactId, SquadId? squadId)
        => new EditTournamentArtifactCommandHandler(DbContext, _services.GetRequiredService<IFusionCache>()).HandleAsync(
            new EditTournamentArtifactCommand
            {
                TournamentId = tournamentId,
                ArtifactId = artifactId,
                Details = new TournamentArtifactDetails
                {
                    Name = "USBC report",
                    Category = ArtifactCategory.Usbc,
                    Audience = ArtifactAudience.StaffOnly,
                    SquadId = squadId
                }
            },
            TestContext.Current.CancellationToken);

    [Fact(DisplayName = "HandleAsync should save the changes")]
    public async Task HandleAsync_ShouldSaveChanges()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var artifact = TournamentArtifactFactory.Create(tournament.Id);
        await SaveAsync(artifact);
        var squadId = tournament.Squads.First().Id;

        // Act
        var result = await EditAsync(tournament.Id, artifact.Id, squadId);

        // Assert
        result.IsError.ShouldBeFalse();
        await using var context = NewContext();
        var saved = await context.TournamentArtifacts.SingleAsync(TestContext.Current.CancellationToken);
        saved.Name.ShouldBe("USBC report");
        saved.Category.ShouldBe(ArtifactCategory.Usbc);
        saved.Audience.ShouldBe(ArtifactAudience.StaffOnly);
        saved.SquadId.ShouldBe(squadId);
    }

    [Fact(DisplayName = "HandleAsync should answer not found for another tournament's artifact")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenArtifactBelongsToAnotherTournament()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var artifact = TournamentArtifactFactory.Create(tournament.Id);
        await SaveAsync(artifact);

        // Act
        var result = await EditAsync(TournamentId.New(), artifact.Id, null);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.NotFound(artifact.Id));
    }

    [Fact(DisplayName = "Removing a squad should clear it from its artifacts")]
    public async Task RemovingSquad_ShouldClearSquadId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync();
        var squadId = tournament.Squads.First().Id;
        var artifact = TournamentArtifactFactory.Create(tournament.Id, squadId: squadId);
        await SaveAsync(artifact);
        await using var context = NewContext();
        var squad = await context.Set<Squad>().SingleAsync(s => s.Id == squadId, ct);

        // Act
        context.Remove(squad);
        await context.SaveChangesAsync(ct);

        // Assert
        await using var check = NewContext();
        (await check.TournamentArtifacts.SingleAsync(ct)).SquadId.ShouldBeNull();
    }
}
