using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Sponsors.GetSponsorDetail;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetTournament;
using Neba.Api.Features.Tournaments.ListTournamentsInSeason;
using Neba.Api.Storage;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Sponsors;
using Neba.TestFactory.Storage;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SidePrizeFunds;

[IntegrationTest]
[Component("Tournaments")]
public sealed class PublicSidePrizeFundReadsTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 10, 4);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season = SeasonFactory.Create(startDate: new(2026, 1, 1), endDate: new(2026, 12, 31));
    private readonly Sponsor _sponsor = SponsorFactory.Create(name: "Acme Lanes", slug: "acme-lanes", isCurrentSponsor: true);
    private readonly Mock<IFileStorageService> _files = new(MockBehavior.Strict);

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.AddRange(_season, _sponsor);
        await _dbContext.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    // Two funds with winners: "Youth" with sponsor and NEBA money, "Senior" with sponsor money only.
    private async Task<Tournament> SeedAsync(TournamentStatus? status = null, DateOnly? day = null)
    {
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create(dateOfBirth: new DateOnly(2011, 3, 1));
        var tournament = TournamentFactory.Create(
            startDate: day ?? Day,
            endDate: day ?? Day,
            seasonId: _season.Id,
            status: status ?? TournamentStatus.Completed);
        var youth = SidePrizeFundFactory.Create(
            tournament.Id,
            name: "Youth",
            nebaMoney: 100m,
            contributions: [SidePrizeFundContributionDefinitionFactory.Create(_sponsor.Id, 500m)],
            places: SidePrizeFundPlaceDefinitionFactory.Paying(600m));
        youth.ReplaceWinners(
            [SidePrizeFundWinnerDefinitionFactory.Create(bowler.Id, amount: 600m)],
            SidePrizeFundFactsFactory.Create(bowlers: new Dictionary<BowlerId, SidePrizeFundBowler>
            {
                [bowler.Id] = SidePrizeFundBowlerFactory.Create()
            })).IsError.ShouldBeFalse();
        var senior = SidePrizeFundFactory.Create(
            tournament.Id,
            name: "Senior",
            nebaMoney: 0m,
            contributions: [SidePrizeFundContributionDefinitionFactory.Create(_sponsor.Id, 50m)],
            places: SidePrizeFundPlaceDefinitionFactory.Paying(50m));
        _dbContext.AddRange(bowler, tournament, youth, senior);
        await _dbContext.SaveChangesAsync(ct);

        return tournament;
    }

    private async Task<TournamentDetailDto> GetAsync(TournamentId id)
    {
        await using var db = fixture.CreateDbContext();
        var handler = new GetTournamentQueryHandler(
            db, _files.Object, TimeProvider.System, new DefendingTeamsReader(db),
            new TournamentSeriesReader(db, _files.Object), new TournamentEntryCountReader(db));
        var result = await handler.HandleAsync(
            new GetTournamentQuery
            {
                Id = id,
                CallerIsAuthenticated = false,
                CallerHasTournamentManagementPermission = false,
                CallerMaySetLanePattern = false
            },
            TestContext.Current.CancellationToken);

        return result.Value;
    }

    [Fact(DisplayName = "The tournament page should get each fund by name with its money, places and winners")]
    public async Task GetTournament_ShouldReturnFunds()
    {
        // Arrange
        var tournament = await SeedAsync();

        // Act
        var result = await GetAsync(tournament.Id);

        // Assert
        result.SidePrizeFunds.Select(fund => fund.Name).ShouldBe(["Senior", "Youth"]);
        var youth = result.SidePrizeFunds.Last();
        youth.Total.ShouldBe(600m);
        youth.Sources.Select(source => (source.Name, source.SponsorSlug, source.Amount))
            .ShouldBe([("Acme Lanes", "acme-lanes", 500m), ("NEBA", null, 100m)]);
        youth.Places.ShouldHaveSingleItem().Amount.ShouldBe(600m);
        youth.Winners.ShouldHaveSingleItem().Amount.ShouldBe(600m);
        result.SidePrizeFunds.First().Sources.ShouldHaveSingleItem().Name.ShouldBe("Acme Lanes");
    }

    [Fact(DisplayName = "A cancelled tournament should show its funds without winners")]
    public async Task GetTournament_ShouldHideWinners_WhenCancelled()
    {
        // Arrange
        var tournament = await SeedAsync(TournamentStatus.Cancelled);

        // Act
        var result = await GetAsync(tournament.Id);

        // Assert
        result.SidePrizeFunds.Count.ShouldBe(2);
        result.SidePrizeFunds.ShouldAllBe(fund => fund.Winners.Count == 0);
    }

    [Fact(DisplayName = "The season list should get each fund's total and sponsor names")]
    public async Task ListTournamentsInSeason_ShouldReturnFunds()
    {
        // Arrange
        await SeedAsync();
        await using var db = fixture.CreateDbContext();
        var handler = new ListTournamentsInSeasonQueryHandler(
            db, _files.Object, TimeProvider.System, new DefendingTeamsReader(db),
            new TournamentSeriesReader(db, _files.Object));

        // Act
        var result = await handler.HandleAsync(
            new ListTournamentsInSeasonQuery
            {
                SeasonId = _season.Id,
                CallerIsAuthenticated = false,
                CallerHasTournamentManagementPermission = false,
                CallerMaySetLanePattern = false
            },
            TestContext.Current.CancellationToken);

        // Assert
        var funds = result.ShouldHaveSingleItem().SidePrizeFunds;
        funds.Select(fund => (fund.Name, fund.Total)).ShouldBe([("Senior", 50m), ("Youth", 600m)]);
        funds.Last().SponsorNames.ShouldBe(["Acme Lanes"]);
    }

    [Fact(DisplayName = "The sponsor page should list the funds it put money in, newest first")]
    public async Task GetSponsorDetail_ShouldReturnFunds()
    {
        // Arrange
        await SeedAsync(day: Day.AddDays(-30));
        var newest = await SeedAsync();
        await using var db = fixture.CreateDbContext();
        var handler = new GetSponsorDetailQueryHandler(db, _files.Object);

        // Act
        var result = await handler.HandleAsync(
            new GetSponsorDetailQuery { Slug = "acme-lanes", CallerHasSponsorManagementPermission = false },
            TestContext.Current.CancellationToken);

        // Assert
        var funds = result.Value.SidePrizeFundsSponsored.ToList();
        funds.Count.ShouldBe(4);
        funds.Take(2).Select(fund => (fund.TournamentId, fund.FundName))
            .ShouldBe([(newest.Id.ToString(), "Senior"), (newest.Id.ToString(), "Youth")]);
        funds[0].StartDate.ShouldBe(Day);
    }

    [Fact(DisplayName = "A sponsor with a logo should give its link on the tournament page")]
    public async Task GetTournament_ShouldReturnSponsorLogoLink()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var link = new Uri("https://files.example/logo.png");
        var logo = StoredFileFactory.Create();
        var sponsor = SponsorFactory.Create(name: "Bolt Pro Shop", slug: "bolt-pro-shop", logo: logo);
        var tournament = TournamentFactory.Create(startDate: Day, endDate: Day, seasonId: _season.Id);
        var fund = SidePrizeFundFactory.Create(
            tournament.Id,
            nebaMoney: 0m,
            contributions: [SidePrizeFundContributionDefinitionFactory.Create(sponsor.Id, 50m)],
            places: SidePrizeFundPlaceDefinitionFactory.Paying(50m));
        _dbContext.AddRange(sponsor, tournament, fund);
        await _dbContext.SaveChangesAsync(ct);
        _files.Setup(f => f.GetBlobUri(logo.Container, logo.Path)).Returns(link);

        // Act
        var result = await GetAsync(tournament.Id);

        // Assert
        result.SidePrizeFunds.ShouldHaveSingleItem().Sources.ShouldHaveSingleItem().LogoUrl.ShouldBe(link);
    }
}