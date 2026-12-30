using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SaveFinalsReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SaveFinalsReports;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SaveFinalsReportsOnChangeTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2027, 7, 11, 23, 0, 0, TimeSpan.Zero);

    private readonly List<SaveFinalsReportJob> _queued = [];

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "A completed Singles tournament should queue the cut sheet and the bracket")]
    public async Task HandleAsync_ShouldQueueBothReports()
    {
        // Arrange
        var tournament = await SeedAsync();

        // Act
        await HandleAsync(tournament.Id);

        // Assert
        _queued.Select(j => j.Report).ShouldBe(["cut-sheet", "bracket"]);
        _queued.ShouldAllBe(j => j.TournamentId == tournament.Id);
    }

    [Theory(DisplayName = "A type with no cut rule should queue nothing")]
    [InlineData("Doubles")]
    [InlineData("Trios")]
    [InlineData("Masters")]
    [InlineData("Invitational")]
    [InlineData("Youth")]
    public async Task HandleAsync_ShouldQueueNothing_WhenNoCutRule(string type)
    {
        // Arrange
        var tournament = await SeedAsync(TournamentType.FromName(type));

        // Act
        await HandleAsync(tournament.Id);

        // Assert
        _queued.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A tournament that is not completed should queue nothing but still mark its copies")]
    [InlineData("Scheduled")]
    [InlineData("Truncated")]
    public async Task HandleAsync_ShouldOnlyMark_WhenNotCompleted(string status)
    {
        // Arrange
        var tournament = await SeedAsync(status: TournamentStatus.FromName(status));
        await SeedCopyAsync(tournament.Id);

        // Act
        await HandleAsync(tournament.Id);

        // Assert
        _queued.ShouldBeEmpty();
        await using var context = fixture.CreateDbContext();
        var copy = await context.TournamentArtifacts.SingleAsync(TestContext.Current.CancellationToken);
        copy.OutdatedAtUtc.ShouldBe(Now);
    }

    [Theory(DisplayName = "The 2027 Tournament of Champions should queue its bracket only once it has match play")]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task HandleAsync_ShouldQueueChampionsBracket_WhenMatchPlayExists(bool played, int expected)
    {
        // Arrange
        var tournament = await SeedAsync(TournamentType.TournamentOfChampions, played: played);

        // Act
        await HandleAsync(tournament.Id);

        // Assert
        _queued.Count.ShouldBe(expected);
        _queued.ShouldAllBe(j => j.Report == "bracket");
    }

    private async Task HandleAsync(TournamentId id)
    {
        await using var context = fixture.CreateDbContext();
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Enqueue(It.IsAny<SaveFinalsReportJob>()))
            .Callback<SaveFinalsReportJob>(_queued.Add)
            .Returns("job");
        var clock = new Mock<TimeProvider>(MockBehavior.Strict);
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        var sut = new SaveFinalsReportsOnChange(
            context, new FinalsMatchPlayReader(context), scheduler.Object, clock.Object);

        await sut.HandleAsync(new FinalsReportsOutdated { TournamentId = id }, TestContext.Current.CancellationToken);
    }

    private async Task<Tournament> SeedAsync(
        TournamentType? type = null, TournamentStatus? status = null, bool played = false)
    {
        var date = new DateOnly(2027, 7, 10);
        var season = SeasonFactory.Create(startDate: new DateOnly(2027, 1, 1), endDate: new DateOnly(2027, 12, 31));
        var tournament = TournamentFactory.Create(
            tournamentType: type,
            startDate: date,
            endDate: date,
            seasonId: season.Id,
            status: status ?? TournamentStatus.Completed);
        await using var context = fixture.CreateDbContext();
        context.AddRange(season, tournament);

        if (played)
        {
            var first = BowlerFactory.Create(legacyId: 1);
            var second = BowlerFactory.Create(legacyId: 2);
            tournament.PutFinalist(new(first.Id, 1)).IsError.ShouldBeFalse();
            tournament.PutFinalist(new(second.Id, 2)).IsError.ShouldBeFalse();
            var match = tournament.AddMatch(new(null, 2, 1, 1, [])).Value;
            tournament.AddMatchCompetitor(match, new(first.Id, true, false, null, [new(1, first.Id, 235)], null))
                .IsError.ShouldBeFalse();
            tournament.AddMatchCompetitor(match, new(second.Id, false, false, null, [new(1, second.Id, 200)], null))
                .IsError.ShouldBeFalse();
            context.AddRange(first, second);
        }

        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task SeedCopyAsync(TournamentId id)
    {
        await using var context = fixture.CreateDbContext();
        context.Add(TournamentArtifactFactory.CreateFromReport(tournamentId: id));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
