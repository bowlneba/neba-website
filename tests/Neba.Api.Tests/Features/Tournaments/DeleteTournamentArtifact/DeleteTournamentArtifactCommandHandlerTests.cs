using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Tournaments.DeleteTournamentArtifact;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.DeleteTournamentArtifact;

[IntegrationTest]
[Component("Tournaments")]
public sealed class DeleteTournamentArtifactCommandHandlerTests(AppDbContextFixture fixture)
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

    [Fact(DisplayName = "HandleAsync should delete the artifact once, queue its file, and accept a second delete")]
    public async Task HandleAsync_ShouldDeleteAndQueueFileOnce()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync();
        var artifact = TournamentArtifactFactory.Create(tournament.Id);
        await SaveAsync(artifact);

        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler
            .Setup(s => s.Enqueue(It.Is<DeleteStoredFilesJob>(job => job.Files.Single().Path == artifact.File.Path)))
            .Returns("job-id");
        var handler = new DeleteTournamentArtifactCommandHandler(
            DbContext, scheduler.Object, _services.GetRequiredService<IFusionCache>());
        var command = new DeleteTournamentArtifactCommand { TournamentId = tournament.Id, ArtifactId = artifact.Id };

        // Act
        var first = await handler.HandleAsync(command, ct);
        var second = await handler.HandleAsync(command, ct);

        // Assert
        first.IsError.ShouldBeFalse();
        second.IsError.ShouldBeFalse();
        (await DbContext.TournamentArtifacts.AnyAsync(ct)).ShouldBeFalse();
        scheduler.Verify(s => s.Enqueue(It.IsAny<DeleteStoredFilesJob>()), Times.Once);
    }
}
