using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetLineage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetLineage;

[IntegrationTest]
[Component("Tournaments")]
public sealed class GetLineageQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2026, 7, 11, 13, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season =
        SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));
    private readonly Bowler _bowler = BowlerFactory.Create(legacyId: 1);

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.AddRange(_season, _bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    // One bowler who bowled both games, and 2 typed finals games: 4 games in all.
    private async Task<Tournament> AddTournamentAsync()
    {
        var tournament = TournamentFactory.Create(
            tournamentType: TournamentType.Masters,
            startDate: DateOnly.FromDateTime(Morning.DateTime),
            endDate: DateOnly.FromDateTime(Morning.DateTime),
            seasonId: _season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: Morning)],
            gamesPerSquad: 2);
        var squadId = tournament.Squads.Single().Id;
        _dbContext.AddRange(
            tournament,
            SquadScoreFactory.Create(squadId, _bowler.Id, 1, 200),
            SquadScoreFactory.Create(squadId, _bowler.Id, 2, 210));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task AddLineageAsync(
        Tournament tournament, LineageFigures? official = null, bool saveFile = true,
        decimal? rate = 10m, decimal? donation = 5m)
    {
        var lineage = TournamentLineageFactory.CreateWithAmounts(tournament.Id, rate, donation, typedFinalsGames: 2);
        if (official is not null)
        {
            var artifact = TournamentArtifactFactory.Create(
                tournament.Id, category: ArtifactCategory.Financial, audience: ArtifactAudience.StaffOnly);
            if (saveFile)
            {
                _dbContext.Add(artifact);
            }

            lineage.RecordOfficial(official, artifact.Id);
        }

        _dbContext.Add(lineage);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    // Four games at $10 less $5.
    private static LineageFigures Figures(int qualifying = 2, decimal rate = 10m, decimal? donation = 5m)
        => LineageFiguresFactory.Create(
            entries: 1, gamesPerSquad: qualifying, finalsGames: 2, rate: rate, trophyDonation: donation);

    private async Task<ErrorOr<LineageDto>> HandleAsync(TournamentId id)
    {
        await using var db = fixture.CreateDbContext();

        return await new GetLineageQueryHandler(
                db, new LineageReader(db, new FinalsCutReader(db), TimeProvider.System))
            .HandleAsync(new GetLineageQuery { TournamentId = id }, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "A tournament with nothing saved should have no rate and the default donation")]
    public async Task HandleAsync_ShouldDefault_WhenNothingSaved()
    {
        // Arrange
        var tournament = await AddTournamentAsync();

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.LineageRate.ShouldBeNull();
        result.Value.TrophyDonation.ShouldBe(50m);
        result.Value.Games.QualifyingGames.ShouldBe(2);
        result.Value.Games.FinalsGames.ShouldBeNull();
        result.Value.Official.ShouldBeNull();
        result.Value.OfficialDiffers.ShouldBeFalse();
    }

    [Theory(DisplayName = "Official figures should differ when the games, rate or donation change")]
    [InlineData(2, 10, 5, false, TestDisplayName = "nothing changed")]
    [InlineData(3, 10, 5, true, TestDisplayName = "games")]
    [InlineData(2, 9, 5, true, TestDisplayName = "rate")]
    [InlineData(2, 10, 6, true, TestDisplayName = "donation")]
    public async Task HandleAsync_ShouldCompareOfficial(int qualifying, int rate, int donation, bool expected)
    {
        // Arrange
        var tournament = await AddTournamentAsync();
        await AddLineageAsync(tournament, Figures(qualifying, rate, donation));

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.OfficialDiffers.ShouldBe(expected);
        result.Value.Official!.TotalGames.ShouldBe(qualifying + 2);
        result.Value.Official.Rate.ShouldBe(rate);
    }

    [Fact(DisplayName = "Official figures should stay put after scores change")]
    public async Task HandleAsync_ShouldKeepOfficial_WhenScoresChange()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await AddTournamentAsync();
        await AddLineageAsync(tournament, Figures());
        var late = BowlerFactory.Create(name: NameFactory.Create(lastName: "Late"), legacyId: 2);
        var squadId = tournament.Squads.Single().Id;
        _dbContext.AddRange(
            late,
            SquadScoreFactory.Create(squadId, late.Id, 1, 180),
            SquadScoreFactory.Create(squadId, late.Id, 2, 190));
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Official!.TotalGames.ShouldBe(4);
        result.Value.Games.TotalGames.ShouldBe(6);
        result.Value.OfficialDiffers.ShouldBeTrue();
    }

    [Fact(DisplayName = "A deleted PDF should give no artifact ID")]
    public async Task HandleAsync_ShouldDropArtifactId_WhenFileIsGone()
    {
        // Arrange
        var tournament = await AddTournamentAsync();
        await AddLineageAsync(tournament, Figures(qualifying: 9), saveFile: false);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Official!.ArtifactId.ShouldBeNull();
        result.Value.OfficialDiffers.ShouldBeFalse();
    }

    [Fact(DisplayName = "Loaded figures, which have no file, should never differ")]
    public async Task HandleAsync_ShouldNotCompareLoadedFigures()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await AddTournamentAsync();
        await AddLineageAsync(tournament, Figures(qualifying: 9));
        await _dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE app.tournament_lineages SET official_artifact_id = NULL", ct);

        // Act
        var result = await HandleAsync(tournament.Id);

        // Assert
        result.Value.Official!.ArtifactId.ShouldBeNull();
        result.Value.OfficialDiffers.ShouldBeFalse();
    }

    [Fact(DisplayName = "A failed read should return an error and no figures")]
    public async Task HandleAsync_ShouldReturnError_WhenTournamentIsUnknown()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe(TournamentErrors.TournamentNotFound(id).Code);
    }
}