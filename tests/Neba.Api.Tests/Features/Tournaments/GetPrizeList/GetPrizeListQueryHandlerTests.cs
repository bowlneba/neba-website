using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetPrizeList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetPrizeList;

[IntegrationTest]
[Component("Tournaments")]
public sealed class GetPrizeListQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 10, 4);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season = SeasonFactory.Create(startDate: new(2026, 1, 1), endDate: new(2026, 12, 31));

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private PrizeListReader CreateReader()
    {
        var db = fixture.CreateDbContext();

        return new PrizeListReader(
            db,
            new QualifyingFieldReader(db),
            new FinalsCutReader(db),
            new BowlerTitlesReader(db),
            new TournamentEntryCountReader(db),
            new FinalsMatchPlayReader(db));
    }

    private async Task<Bowler> AddBowlerAsync(string lastName, DateOnly? born = null, string? usbcId = null)
    {
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(lastName: lastName), dateOfBirth: born ?? new DateOnly(1980, 1, 1), usbcId: usbcId);
        _dbContext.Add(bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    // Each bowler's place is their position in the list, and their two games are the given score and score + 10.
    private async Task<Tournament> AddTournamentAsync(
        IReadOnlyList<(Bowler Bowler, int Score, decimal Prize)> field,
        TournamentType? type = null,
        DateOnly? date = null,
        decimal entryFee = 100m,
        IReadOnlyList<Bowler>? finalists = null)
    {
        var ct = TestContext.Current.CancellationToken;
        var day = date ?? Day;
        var tournament = TournamentFactory.Create(
            tournamentType: type, startDate: day, endDate: day, seasonId: _season.Id, entryFee: entryFee);
        tournament.AddSquad(new DateTimeOffset(day, new TimeOnly(15, 0), TimeSpan.Zero)).IsError.ShouldBeFalse();
        tournament.CompleteTournament(entryCount: 100).IsError.ShouldBeFalse();
        for (var i = 0; i < field.Count; i++)
        {
            tournament.AddResult(field[i].Bowler.Id, i + 1, field[i].Prize, 10).IsError.ShouldBeFalse();
        }

        tournament.MarkResultsRecorded(SidePrizeFactsFactory.ValidResultsRecordedAt).IsError.ShouldBeFalse();
        var seed = 1;
        foreach (var finalist in finalists ?? [])
        {
            tournament.PutFinalist(new(finalist.Id, seed++)).IsError.ShouldBeFalse();
        }

        _dbContext.Add(tournament);
        var squadId = tournament.Squads.Single().Id;
        foreach (var (bowler, score, _) in field)
        {
            _dbContext.AddRange(
                SquadScoreFactory.Create(squadId, bowler.Id, 1, score),
                SquadScoreFactory.Create(squadId, bowler.Id, 2, score + 10));
        }

        await _dbContext.SaveChangesAsync(ct);

        return tournament;
    }

    private async Task<ErrorOr<PrizeListDto>> HandleAsync(TournamentId id)
    {
        await using var db = fixture.CreateDbContext();

        return await new GetPrizeListQueryHandler(db, CreateReader())
            .HandleAsync(new() { TournamentId = id }, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "HandleAsync should give not found for an unknown tournament")]
    public async Task HandleAsync_ShouldGiveNotFound()
    {
        // Arrange
        // Act
        var result = await HandleAsync(TournamentId.New());

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync should show suggestions, and place money without them, until the first save")]
    public async Task HandleAsync_ShouldShowSuggestions_WhenNeverSaved()
    {
        // Arrange
        var top = await AddBowlerAsync("Top");
        var second = await AddBowlerAsync("Second");
        var youth = await AddBowlerAsync("Youth", born: new DateOnly(2012, 1, 1));
        var tournament = await AddTournamentAsync(
            [(top, 250, 500m), (second, 230, 200m), (youth, 200, 0m)], finalists: [top]);

        // Act
        var list = (await HandleAsync(tournament.Id)).Value;

        // Assert
        list.IsOpen.ShouldBeTrue();
        list.SavedAtUtc.ShouldBeNull();
        list.SidePrizes.ShouldBeEmpty();
        list.Suggestions.Select(p => p.Kind).ShouldBe(["HighQualifier", "Ball"]);
        list.PlacePrizes.Select(p => (p.PlaceMoney, p.RecordedMoney)).ShouldBe([(425m, 500m), (200m, 200m)]);
        list.Bowlers.Select(b => b.BowlerId)
            .ShouldBe([second.Id.ToString(), top.Id.ToString(), youth.Id.ToString()]);
        list.Bowlers.Single(b => b.MayTakeScholarship).BowlerId.ShouldBe(youth.Id.ToString());
        list.Bowlers.ShouldAllBe(b => !b.IsRemoved);
        list.PublicCopy.ShouldBeNull();
        list.UsbcCopy.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should give the saved prizes and say which copy is out of date")]
    public async Task HandleAsync_ShouldCheckCopies()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await AddBowlerAsync("Solo");
        var tournament = await AddTournamentAsync([(bowler, 250, 500m)]);
        _dbContext.Add(TournamentPrizeListFactory.CreateSaved(
            [SidePrizeDefinitionFactory.HighSideCut(bowler.Id)], tournament.Id, highSideCutTotal: 50m));
        await _dbContext.SaveChangesAsync(ct);
        var data = (await CreateReader().ReadAsync(tournament.Id, ct)).Value;
        var current = PrizeListModelBuilder.Fingerprint(
            PrizeListModelBuilder.Build(data, data.SavedPrizes!), PrizeListCopy.Public);
        var publicCopy = TournamentArtifact.CreateFromPrizeList(
            tournament.Id, PrizeListCopy.Public,
            TournamentArtifactFactory.CreateFile(path: "tournaments/artifacts/prize-lists/1.pdf"),
            current, TournamentArtifactFactory.ValidAddedAtUtc);
        var usbcCopy = TournamentArtifact.CreateFromPrizeList(
            tournament.Id, PrizeListCopy.Usbc,
            TournamentArtifactFactory.CreateFile(path: "tournaments/artifacts/prize-lists/2.pdf"),
            new string('0', 64), TournamentArtifactFactory.ValidAddedAtUtc);
        _dbContext.AddRange(publicCopy, usbcCopy);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var list = (await HandleAsync(tournament.Id)).Value;

        // Assert
        list.SidePrizes.ShouldHaveSingleItem().Amount.ShouldBe(50m);
        list.HighSideCutTotal.ShouldBe(50m);
        list.PublicCopy.ShouldBe(new SavedCopyDto(publicCopy.Id.ToString(), publicCopy.AddedAtUtc, false));
        list.UsbcCopy.ShouldNotBeNull().IsOutOfDate.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync should mark a saved winner the records no longer support")]
    public async Task HandleAsync_ShouldMarkRemovedWinner()
    {
        // Arrange
        var bowler = await AddBowlerAsync("Solo");
        var gone = await AddBowlerAsync("Gone");
        var tournament = await AddTournamentAsync([(bowler, 250, 500m)]);
        _dbContext.Add(TournamentPrizeListFactory.CreateSaved(
            [SidePrizeDefinitionFactory.Ball(gone.Id)], tournament.Id));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var list = (await HandleAsync(tournament.Id)).Value;

        // Assert
        list.Bowlers.Single(b => b.IsRemoved).BowlerId.ShouldBe(gone.Id.ToString());
    }

    [Fact(DisplayName = "HandleAsync should list unused entry holders at a Tournament of Champions")]
    public async Task HandleAsync_ShouldListUnusedEntryHolders()
    {
        // Arrange
        var bowled = await AddBowlerAsync("Bowled");
        var missing = await AddBowlerAsync("Missing");
        var earlier = TournamentFactory.Create(startDate: new(2026, 3, 1), endDate: new(2026, 3, 1), seasonId: _season.Id);
        _dbContext.Add(earlier);
        _dbContext.Add(HistoricalTournamentChampionFactory.Create(missing, earlier));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var tournament = await AddTournamentAsync(
            [(bowled, 250, 500m)], TournamentType.TournamentOfChampions, entryFee: 150m);

        // Act
        var list = (await HandleAsync(tournament.Id)).Value;

        // Assert
        list.UnusedEntryHolders.ShouldHaveSingleItem().BowlerId.ShouldBe(missing.Id.ToString());
        list.UnusedEntryAmount.ShouldBe(150m);
        list.TitleWinners.ShouldHaveSingleItem().EarlierTitleName.ShouldBeNull();
    }
}
