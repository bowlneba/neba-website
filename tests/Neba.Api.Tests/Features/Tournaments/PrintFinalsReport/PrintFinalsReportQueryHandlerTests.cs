using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Features.Tournaments.PrintFinalsReport;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using UglyToad.PdfPig;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.PrintFinalsReport;

[IntegrationTest]
[Component("Tournaments")]
public sealed class PrintFinalsReportQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string ForfeitReason = "Arrived without shoes";

    private static readonly DateTimeOffset Morning = new(2026, 7, 11, 13, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly FusionCache _cache = new(new FusionCacheOptions());

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private PrintFinalsReportQueryHandler Handler()
        => new(new FinalsReportBuilder(
            new QualifyingFieldReader(_dbContext),
            new FinalsMatchPlayReader(_dbContext),
            new FinalsCutReader(_dbContext),
            new ReportHeadingReader(
                _dbContext,
                new Mock<IFileStorageService>(MockBehavior.Strict).Object,
                new Mock<IImageResizer>(MockBehavior.Strict).Object,
                _cache,
                new FakeLogger<ReportHeadingReader>()),
            TimeProvider.System));

    // Two bowlers with birth dates, one of whom forfeited the final for a reason.
    private async Task<TournamentId> SeedAsync()
    {
        var date = DateOnly.FromDateTime(Morning.DateTime);
        var season = SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));
        var squad = SquadFactory.Create(bowlingDateTime: Morning);
        var tournament = TournamentFactory.Create(
            startDate: date, endDate: date, seasonId: season.Id, squads: [squad],
            gamesPerSquad: 1, squadCutRatio: 2m, finalsRatio: 1m);
        var winner = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Al", lastName: "Winner"),
            dateOfBirth: new DateOnly(1951, 3, 17), legacyId: 1);
        var absent = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Bo", lastName: "Absent"),
            dateOfBirth: new DateOnly(1952, 4, 18), legacyId: 2);

        tournament.PutFinalist(new(winner.Id, 1)).IsError.ShouldBeFalse();
        tournament.PutFinalist(new(absent.Id, 2)).IsError.ShouldBeFalse();
        var match = tournament.AddMatch(new(null, 2, 1, 1, [])).Value;
        tournament.AddMatchCompetitor(match, new(winner.Id, true, false, null, [new(1, winner.Id, 235)], null))
            .IsError.ShouldBeFalse();
        tournament.AddMatchCompetitor(match, new(absent.Id, false, true, ForfeitReason, [], null))
            .IsError.ShouldBeFalse();

        _dbContext.AddRange(season, winner, absent, tournament);
        _dbContext.AddRange(
            SquadScoreFactory.Create(squadId: tournament.Squads.Single().Id, bowlerId: winner.Id, value: 230),
            SquadScoreFactory.Create(squadId: tournament.Squads.Single().Id, bowlerId: absent.Id, value: 220));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament.Id;
    }

    private static string TextOf(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);

        return string.Join('\n', document.GetPages().Select(page => page.Text));
    }

    [Theory(DisplayName = "No report should print a birth date, an age or a forfeit reason")]
    [InlineData("cut-sheet")]
    [InlineData("bracket")]
    [InlineData("finals-recap-sheet")]
    public async Task HandleAsync_ShouldPrintNothingPrivate(string report)
    {
        // Arrange
        var id = await SeedAsync();

        // Act
        var result = await Handler().HandleAsync(
            new() { TournamentId = id, Report = FinalsReport.FromSegment(report)! },
            TestContext.Current.CancellationToken);

        // Assert
        var text = TextOf(result.Value.Content);
        text.ShouldContain("Winner");
        text.ShouldNotContain("1951");
        text.ShouldNotContain("1952");
        text.ShouldNotContain("3/17");
        text.ShouldNotContain("March 17");
        // The word on its own: "Page" holds it.
        text.ShouldNotMatch(@"\b[Aa]ge\b");
        text.ShouldNotContain("shoes", Case.Insensitive);
    }

    [Fact(DisplayName = "A report that cannot print should give the reason")]
    public async Task HandleAsync_ShouldReturnReason_WhenNotFound()
    {
        // Arrange

        // Act
        var result = await Handler().HandleAsync(
            new() { TournamentId = TournamentId.New(), Report = FinalsReport.CutSheet },
            TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }
}