using System.Text;

using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrintLineage;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.PrintLineage;

[IntegrationTest]
[Component("Tournaments")]
public sealed class PrintLineageQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season =
        SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));
    private readonly FusionCache _cache = new(new FusionCacheOptions());

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task<ErrorOr<LineageFileDto>> HandleAsync(TournamentId id)
    {
        await using var db = fixture.CreateDbContext();
        var heading = new ReportHeadingReader(
            db, new Mock<IFileStorageService>(MockBehavior.Strict).Object,
            new Mock<IImageResizer>(MockBehavior.Strict).Object, _cache, NullLogger<ReportHeadingReader>.Instance);

        return await new PrintLineageQueryHandler(
                db, new LineageReader(db, new FinalsCutReader(db), TimeProvider.System), heading, TimeProvider.System)
            .HandleAsync(
                new PrintLineageQuery { TournamentId = id, IncludeSquads = true },
                TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Printing should give a PDF and store nothing")]
    public async Task HandleAsync_ShouldPrintAndStoreNothing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 7, 11), endDate: new DateOnly(2026, 7, 11), seasonId: _season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: new DateTimeOffset(2026, 7, 11, 13, 0, 0, TimeSpan.Zero))],
            gamesPerSquad: 5);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.FileName.ShouldBe("lineage-2026-07-11.pdf");
        Encoding.ASCII.GetString(result.Value.Content, 0, 4).ShouldBe("%PDF");
        (await _dbContext.TournamentLineages.CountAsync(ct)).ShouldBe(0);
        (await _dbContext.TournamentArtifacts.CountAsync(ct)).ShouldBe(0);
    }

    [Fact(DisplayName = "A failed read should return an error and no file")]
    public async Task HandleAsync_ShouldReturnError_WhenTournamentIsUnknown()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Code.ShouldBe(TournamentErrors.TournamentNotFound(id).Code);
    }
}
