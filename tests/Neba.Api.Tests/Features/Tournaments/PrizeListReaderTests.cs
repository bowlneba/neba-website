using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[IntegrationTest]
[Component("Tournaments")]
public sealed class PrizeListReaderTests(AppDbContextFixture fixture)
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

    private async Task<PrizeListData> ReadAsync(TournamentId id)
        => (await CreateReader().ReadAsync(id, TestContext.Current.CancellationToken)).Value;

    [Fact(DisplayName = "ReadAsync should give not found for an unknown tournament")]
    public async Task ReadAsync_ShouldGiveNotFound()
    {
        // Arrange
        // Act
        var result = await CreateReader().ReadAsync(TournamentId.New(), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }

    [Theory(DisplayName = "ReadFactsAsync should give the same facts as the full read")]
    [InlineData(false, TestDisplayName = "Singles")]
    [InlineData(true, TestDisplayName = "Tournament of Champions")]
    public async Task ReadFactsAsync_ShouldMatchTheFullRead(bool isChampions)
    {
        // Arrange
        var holder = await AddBowlerAsync("Holder");
        var top = await AddBowlerAsync("Top");
        var youth = await AddBowlerAsync("Youth", born: new DateOnly(2012, 1, 1));
        await AddTournamentAsync([(holder, 250, 500m)], date: new DateOnly(2026, 3, 1));
        var tournament = await AddTournamentAsync(
            [(top, 250, 500m), (youth, 200, 0m)],
            isChampions ? TournamentType.TournamentOfChampions : null,
            finalists: [top]);
        var expected = (await ReadAsync(tournament.Id)).ToFacts();

        // Act
        var facts = (await CreateReader().ReadFactsAsync(tournament.Id, TestContext.Current.CancellationToken)).Value;

        // Assert
        facts.TournamentType.ShouldBe(expected.TournamentType);
        facts.Status.ShouldBe(expected.Status);
        facts.ResultsRecordedAt.ShouldBe(expected.ResultsRecordedAt);
        facts.EndDate.ShouldBe(expected.EndDate);
        facts.TitleEligible.ShouldBe(expected.TitleEligible);
        facts.BowlerIds.ShouldBe(expected.BowlerIds, ignoreOrder: true);
        facts.FirstPlaceIds.ShouldBe(expected.FirstPlaceIds, ignoreOrder: true);
        facts.UnusedEntryHolderIds.ShouldBe(expected.UnusedEntryHolderIds, ignoreOrder: true);
        facts.UnusedEntryHolderIds.ShouldBe(isChampions ? [holder.Id] : [], ignoreOrder: true);
        facts.DatesOfBirth.OrderBy(b => b.Key.ToString()).ShouldBe(expected.DatesOfBirth.OrderBy(b => b.Key.ToString()));
    }

    [Fact(DisplayName = "ReadFactsAsync should give not found for an unknown tournament")]
    public async Task ReadFactsAsync_ShouldGiveNotFound()
    {
        // Arrange
        // Act
        var result = await CreateReader().ReadFactsAsync(TournamentId.New(), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }

    [Fact(DisplayName = "ReadAsync should order qualifiers, count every game and suggest from them")]
    public async Task ReadAsync_ShouldReadSingles()
    {
        // Arrange
        var top = await AddBowlerAsync("Top", usbcId: "123-45");
        var second = await AddBowlerAsync("Second");
        var youth = await AddBowlerAsync("Youth", born: new DateOnly(2012, 1, 1));
        var tournament = await AddTournamentAsync(
            [(top, 250, 500m), (second, 230, 200m), (youth, 200, 0m)], finalists: [top]);

        // Act
        var data = await ReadAsync(tournament.Id);

        // Assert
        data.IsOpen.ShouldBeTrue();
        data.Suggestion.Order.Select(p => p.Id).ShouldBe([top.Id.Value, second.Id.Value, youth.Id.Value]);
        data.PinTotals[top.Id].ShouldBe(new PinTotal(2, 510));
        data.Minors.ShouldBe([youth.Id]);
        data.Bowlers[top.Id].UsbcId.ShouldBe("123-45");
        data.TournamentBowlerIds.Count.ShouldBe(3);
        data.Entries.ShouldBe(3);
        data.Finalists.ShouldBe(1);
        data.SavedPrizes.ShouldBeNull();
        data.UnusedEntryAmount.ShouldBeNull();
    }

    [Fact(DisplayName = "ReadAsync should find the earlier title that holds a winner's entry and pay cash")]
    public async Task ReadAsync_ShouldFindHeldEntry()
    {
        // Arrange
        var winner = await AddBowlerAsync("Winner");
        var earlier = TournamentFactory.Create(
            name: "Spring Open", startDate: new(2026, 3, 1), endDate: new(2026, 3, 1), seasonId: _season.Id);
        var champions = TournamentFactory.Create(
            tournamentType: TournamentType.TournamentOfChampions, startDate: new(2026, 12, 13), endDate: new(2026, 12, 13),
            seasonId: _season.Id, entryFee: 125m);
        _dbContext.AddRange(earlier, champions);
        _dbContext.Add(HistoricalTournamentChampionFactory.Create(winner, earlier));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var tournament = await AddTournamentAsync([(winner, 250, 500m)]);
        await using var db = fixture.CreateDbContext();
        await db.Database.ExecuteSqlRawAsync(
            "UPDATE app.tournaments SET title_eligible = true", TestContext.Current.CancellationToken);

        // Act
        var data = await ReadAsync(tournament.Id);

        // Assert
        data.Suggestion.CashTitleIds.ShouldBe([winner.Id]);
        data.HeldEntries[winner.Id].TournamentName.ShouldBe("Spring Open");
        data.TitleCashAmount.ShouldBe(125m);
    }

    [Fact(DisplayName = "ReadAsync should list holders who did not bowl the Tournament of Champions")]
    public async Task ReadAsync_ShouldListUnusedEntryHolders()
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
        var data = await ReadAsync(tournament.Id);

        // Assert
        data.UnusedEntryHolderIds.ShouldBe([missing.Id]);
        data.Bowlers.Keys.ShouldContain(missing.Id);
        data.UnusedEntryAmount.ShouldBe(150m);
    }

    [Fact(DisplayName = "ReadAsync should not rank a team event, and should count finalist teams")]
    public async Task ReadAsync_ShouldReadDoubles()
    {
        // Arrange
        var first = await AddBowlerAsync("First");
        var second = await AddBowlerAsync("Second");
        var tournament = await AddTournamentAsync(
            [(first, 250, 500m), (second, 230, 500m)], TournamentType.Doubles, finalists: [first, second]);

        // Act
        var data = await ReadAsync(tournament.Id);

        // Assert
        data.Suggestion.Order.ShouldBeEmpty();
        data.Finalists.ShouldBe(1);
        data.PinTotals[first.Id].ShouldBe(new PinTotal(2, 510));
    }

    [Fact(DisplayName = "ReadAsync should give the saved side prizes")]
    public async Task ReadAsync_ShouldReadSavedList()
    {
        // Arrange
        var bowler = await AddBowlerAsync("Solo");
        var tournament = await AddTournamentAsync([(bowler, 250, 500m)]);
        _dbContext.Add(TournamentPrizeListFactory.CreateSaved(
            [SidePrizeDefinitionFactory.HighSideCut(bowler.Id)], tournament.Id, highSideCutTotal: 50m));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var data = await ReadAsync(tournament.Id);

        // Assert
        data.SavedPrizes.ShouldNotBeNull().ShouldHaveSingleItem().Amount.ShouldBe(50m);
        data.Suggestion.Saved.ShouldBe(data.SavedPrizes);
        data.HighSideCutTotal.ShouldBe(50m);
        data.SavedAtUtc.ShouldBe(TournamentPrizeListFactory.ValidSavedAtUtc);
    }

    [Fact(DisplayName = "ReadAsync should not count a holder with a paid registration, scores or a finals place as unused")]
    public async Task ReadAsync_ShouldNotListHoldersWhoUsedTheEntry()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var top = await AddBowlerAsync("Top");
        var scored = await AddBowlerAsync("Scored");
        var finalist = await AddBowlerAsync("Finalist");
        var noShow = await AddBowlerAsync("NoShow");
        var unpaid = await AddBowlerAsync("Unpaid");
        var earlier = TournamentFactory.Create(startDate: new(2026, 3, 1), endDate: new(2026, 3, 1), seasonId: _season.Id);
        _dbContext.Add(earlier);
        _dbContext.AddRange(
            HistoricalTournamentChampionFactory.Create(scored, earlier),
            HistoricalTournamentChampionFactory.Create(finalist, earlier),
            HistoricalTournamentChampionFactory.Create(noShow, earlier),
            HistoricalTournamentChampionFactory.Create(unpaid, earlier));
        await _dbContext.SaveChangesAsync(ct);
        var tournament = await AddTournamentAsync(
            [(top, 250, 500m)], TournamentType.TournamentOfChampions, finalists: [finalist]);
        var squadId = tournament.Squads.Single().Id;
        _dbContext.AddRange(
            SquadScoreFactory.Create(squadId, scored.Id, 1, 180),
            RegistrationFactory.Create(squadId, noShow.Id, legacyId: 1),
            RegistrationFactory.Create(squadId, unpaid.Id, RegistrationStatus.Reserved, legacyId: 2, hasLane: false));
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var data = await ReadAsync(tournament.Id);

        // Assert
        data.UnusedEntryHolderIds.ShouldBe([unpaid.Id]);
    }

    [Fact(DisplayName = "ReadAsync should read each side prize fund's winners")]
    public async Task ReadAsync_ShouldReadSideFundWinners()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await AddBowlerAsync("Young", born: new DateOnly(2011, 3, 1));
        var tournament = await AddTournamentAsync([(bowler, 200, 100m)]);
        var fund = SidePrizeFundFactory.Create(tournament.Id);
        fund.ReplaceWinners(
            [SidePrizeFundWinnerDefinitionFactory.Create(bowler.Id, isScholarship: true)],
            SidePrizeFundFactsFactory.Create(
                bowlers: new Dictionary<BowlerId, SidePrizeFundBowler> { [bowler.Id] = SidePrizeFundBowlerFactory.Create() }))
            .IsError.ShouldBeFalse();
        _dbContext.SidePrizeFunds.Add(fund);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var data = await ReadAsync(tournament.Id);

        // Assert
        var saved = data.Funds.ShouldHaveSingleItem();
        saved.Name.ShouldBe("Youth Prize Fund");
        saved.Winners.ShouldHaveSingleItem().ShouldBe(new PrizeListSavedFundWinner(bowler.Id, 1, 100m, true));
        data.Bowlers.ShouldContainKey(bowler.Id);
    }
}
