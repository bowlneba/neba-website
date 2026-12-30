using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Features.Tournaments.ListFinalsReports;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.ListFinalsReports;

[IntegrationTest]
[Component("Tournaments")]
public sealed class ListFinalsReportsQueryHandlerDatabaseTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly FusionCache _cache = new(new FusionCacheOptions());

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
    }

    [Fact(DisplayName = "An unknown tournament should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentDoesNotExist()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }

    [Fact(DisplayName = "The reports should come in order, each with only its own tournament's saved copy")]
    public async Task HandleAsync_ShouldMatchCopiesToReports()
    {
        // Arrange
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        var other = TournamentFactory.Create(seasonId: season.Id);
        var copy = TournamentArtifactFactory.CreateFromReport(
            tournament.Id,
            FinalsReport.Bracket,
            TournamentArtifactFactory.CreateFile(path: "tournaments/artifacts/reports/1.pdf"));
        copy.MarkOutdated(TournamentArtifactFactory.ValidAddedAtUtc.AddHours(1));
        var others = TournamentArtifactFactory.CreateFromReport(
            other.Id,
            FinalsReport.CutSheet,
            TournamentArtifactFactory.CreateFile(path: "tournaments/artifacts/reports/2.pdf"));
        await using (var context = fixture.CreateDbContext())
        {
            context.AddRange(season, tournament, other, copy, others);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Select(r => r.Report).ShouldBe(["cut-sheet", "bracket", "finals-recap-sheet"]);
        result.Value.Select(r => r.SavedCopy).ShouldBe(
        [
            null,
            FinalsReportSavedCopyDtoFactory.Create(
                copy.Id.Value.ToString(), copy.AddedAtUtc, copy.OutdatedAtUtc),
            null,
        ]);
    }

    private async Task<ErrorOr.ErrorOr<IReadOnlyCollection<FinalsReportDto>>> HandleAsync(TournamentId id)
    {
        await using var context = fixture.CreateDbContext();

        // Listing the reports makes no file and reads no logo.
        var builder = new FinalsReportBuilder(
            new QualifyingFieldReader(context),
            new FinalsMatchPlayReader(context),
            new FinalsCutReader(context),
            new ReportHeadingReader(
                context,
                new Mock<IFileStorageService>(MockBehavior.Strict).Object,
                new Mock<IImageResizer>(MockBehavior.Strict).Object,
                _cache,
                NullLogger<ReportHeadingReader>.Instance),
            TimeProvider.System);

        return await new ListFinalsReportsQueryHandler(builder, context)
            .HandleAsync(new() { TournamentId = id }, TestContext.Current.CancellationToken);
    }
}