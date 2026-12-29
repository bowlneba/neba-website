using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Caching;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.AddTournamentArtifact;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;
using Neba.TestFactory.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.AddTournamentArtifact;

[IntegrationTest]
[Component("Tournaments")]
public sealed class AddTournamentArtifactCommandHandlerTests(AppDbContextFixture fixture)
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

    private Task<ErrorOr<TournamentArtifactId>> AddAsync(TournamentId tournamentId, StoredFile file, SquadId? squadId = null)
        => new AddTournamentArtifactCommandHandler(
                DbContext,
                _services.GetRequiredService<IFusionCache>(),
                new FakeTimeProvider(TournamentArtifactFactory.ValidAddedAtUtc))
            .HandleAsync(
                new AddTournamentArtifactCommand
                {
                    TournamentId = tournamentId,
                    Details = new TournamentArtifactDetails
                    {
                        Name = "Cut sheet",
                        Category = ArtifactCategory.Results,
                        Audience = ArtifactAudience.Public,
                        SquadId = squadId
                    },
                    File = file,
                    AddedBy = TournamentArtifactFactory.ValidAddedBy
                },
                TestContext.Current.CancellationToken);

    private Task StageAsync(StoredFile file)
        => SaveAsync(PendingUploadFactory.Create(file.Container, file.Path));

    [Fact(DisplayName = "HandleAsync should save the artifact and claim the upload")]
    public async Task HandleAsync_ShouldSaveArtifactAndClaimUpload()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var file = TournamentArtifactFactory.CreateFile();
        await StageAsync(file);

        // Act
        var result = await AddAsync(tournament.Id, file);

        // Assert
        result.IsError.ShouldBeFalse();
        await using var context = NewContext();
        var saved = await context.TournamentArtifacts.SingleAsync(TestContext.Current.CancellationToken);
        saved.Id.ShouldBe(result.Value);
        saved.AddedBy.ShouldBe(TournamentArtifactFactory.ValidAddedBy);
        saved.AddedAtUtc.ShouldBe(TournamentArtifactFactory.ValidAddedAtUtc);
        saved.Category.ShouldBe(ArtifactCategory.Results);
        (await context.PendingUploads.AnyAsync(TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should refuse a file staged by another upload")]
    public async Task HandleAsync_ShouldRefuse_WhenStagedElsewhere()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var file = TournamentArtifactFactory.CreateFile(container: "bowlneba-public", path: "uploads/news/attachments/a.pdf");
        await StageAsync(file);

        // Act
        var result = await AddAsync(tournament.Id, file);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.FileNotUploaded);
    }

    [Fact(DisplayName = "HandleAsync should refuse a file that was never staged")]
    public async Task HandleAsync_ShouldRefuse_WhenNotPending()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();

        // Act
        var result = await AddAsync(tournament.Id, TournamentArtifactFactory.CreateFile());

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.FileNotUploaded);
    }

    [Fact(DisplayName = "HandleAsync should take a squad of the tournament and refuse any other")]
    public async Task HandleAsync_ShouldCheckTheSquad()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var file = TournamentArtifactFactory.CreateFile();
        await StageAsync(file);
        var squadId = tournament.Squads.First().Id;

        // Act
        var other = await AddAsync(tournament.Id, file, SquadId.New());
        var own = await AddAsync(tournament.Id, file, squadId);

        // Assert
        other.FirstError.ShouldBe(TournamentArtifactErrors.SquadNotInTournament);
        own.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should answer not found for a missing tournament")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await AddAsync(id, TournamentArtifactFactory.CreateFile());

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.TournamentNotFound(id));
    }

    private async Task SeedListCacheAsync(TournamentId tournamentId)
    {
        var descriptor = CacheDescriptors.Tournaments.Artifacts(tournamentId);
        await _services.GetRequiredService<IFusionCache>().SetAsync(
            descriptor.Key, "cached", tags: descriptor.Tags, token: TestContext.Current.CancellationToken);
    }

    private async Task<bool> ListIsCachedAsync(TournamentId tournamentId)
        => (await _services.GetRequiredService<IFusionCache>().TryGetAsync<string>(
            CacheDescriptors.Tournaments.Artifacts(tournamentId).Key, token: TestContext.Current.CancellationToken)).HasValue;

    [Fact(DisplayName = "HandleAsync should drop the tournament's cached list")]
    public async Task HandleAsync_ShouldEvictTheList_WhenAdded()
    {
        // Arrange
        var tournament = await SeedTournamentAsync();
        var file = TournamentArtifactFactory.CreateFile();
        await StageAsync(file);
        await SeedListCacheAsync(tournament.Id);

        // Act
        await AddAsync(tournament.Id, file);

        // Assert
        (await ListIsCachedAsync(tournament.Id)).ShouldBeFalse();
    }
}