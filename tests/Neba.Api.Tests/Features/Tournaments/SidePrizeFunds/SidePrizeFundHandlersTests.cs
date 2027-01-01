using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.CreateSidePrizeFund;
using Neba.Api.Features.Tournaments.DeleteSidePrizeFund;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EditSidePrizeFund;
using Neba.Api.Features.Tournaments.ListSidePrizeFunds;
using Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Sponsors;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.SidePrizeFunds;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SidePrizeFundHandlersTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 10, 4);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season = SeasonFactory.Create(startDate: new(2026, 1, 1), endDate: new(2026, 12, 31));
    private readonly Sponsor _sponsor = SponsorFactory.Create();
    private readonly FusionCache _cache = new(new FusionCacheOptions());
    private readonly Mock<IKeyedLockProvider> _locks = new(MockBehavior.Strict);
    private readonly Mock<IDisposable> _lock = new(MockBehavior.Strict);
    private readonly Mock<IDomainEventPublisher> _publisher = new(MockBehavior.Strict);

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.AddRange(_season, _sponsor);
        await _dbContext.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private IKeyedLockProvider Locks(TournamentId id)
    {
        _lock.Setup(l => l.Dispose());
        _locks
            .Setup(l => l.TryAcquireAsync(SidePrizeFundLock.Key(id), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_lock.Object);

        return _locks.Object;
    }

    // One finished singles tournament with one youth who placed first.
    private async Task<(Tournament Tournament, Bowler Youth)> SeedAsync(TournamentType? type = null)
    {
        var youth = BowlerFactory.Create(dateOfBirth: new DateOnly(2011, 3, 1), gender: Gender.Male);
        var tournament = TournamentFactory.Create(
            startDate: Day,
            endDate: Day,
            seasonId: _season.Id,
            tournamentType: type,
            status: TournamentStatus.Completed,
            results: [TournamentResultFactory.Create(bowlerId: youth.Id, place: 1, prizeMoney: 100m)]);
        tournament.MarkResultsRecorded(SidePrizeFactsFactory.ValidResultsRecordedAt).IsError.ShouldBeFalse();
        _dbContext.AddRange(youth, tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return (tournament, youth);
    }

    private SidePrizeFundDefinition Definition(string? name = null, SponsorId? sponsorId = null)
        => SidePrizeFundDefinitionFactory.Create(
            name,
            nebaMoney: 100m,
            contributions: [SidePrizeFundContributionDefinitionFactory.Create(sponsorId ?? _sponsor.Id, 500m)]);

    private async Task<ErrorOr<SidePrizeFundId>> CreateAsync(TournamentId id, SidePrizeFundDefinition definition)
    {
        await using var db = fixture.CreateDbContext();

        return await new CreateSidePrizeFundCommandHandler(db, new SidePrizeFundReader(db), Locks(id), _cache)
            .HandleAsync(
                new CreateSidePrizeFundCommand { TournamentId = id, Fund = definition },
                TestContext.Current.CancellationToken);
    }

    private async Task<ErrorOr<Updated>> EditAsync(TournamentId id, SidePrizeFundId fundId, SidePrizeFundDefinition definition)
    {
        await using var db = fixture.CreateDbContext();

        return await new EditSidePrizeFundCommandHandler(db, Locks(id), _cache)
            .HandleAsync(
                new EditSidePrizeFundCommand { TournamentId = id, FundId = fundId, Fund = definition },
                TestContext.Current.CancellationToken);
    }

    private async Task<ErrorOr<Deleted>> DeleteAsync(TournamentId id, SidePrizeFundId fundId)
    {
        await using var db = fixture.CreateDbContext();

        return await new DeleteSidePrizeFundCommandHandler(db, Locks(id), _cache, _publisher.Object)
            .HandleAsync(
                new DeleteSidePrizeFundCommand { TournamentId = id, FundId = fundId },
                TestContext.Current.CancellationToken);
    }

    private async Task<ErrorOr<SidePrizeFundsDto>> ListAsync(TournamentId id)
    {
        await using var db = fixture.CreateDbContext();

        return await new ListSidePrizeFundsQueryHandler(db, new SidePrizeFundReader(db))
            .HandleAsync(new ListSidePrizeFundsQuery { TournamentId = id }, TestContext.Current.CancellationToken);
    }

    private async Task SaveWinnerAsync(TournamentId id, SidePrizeFundId fundId, BowlerId bowlerId)
    {
        await using var db = fixture.CreateDbContext();
        var fund = await db.SidePrizeFunds.Include(f => f.Winners)
            .SingleAsync(f => f.Id == fundId, TestContext.Current.CancellationToken);
        var facts = (await new SidePrizeFundReader(db).ReadFactsAsync(id, TestContext.Current.CancellationToken)).Value;
        fund.ReplaceWinners([SidePrizeFundWinnerDefinitionFactory.Create(bowlerId, amount: 600m)], facts)
            .IsError.ShouldBeFalse();
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Create should save the fund and clear the tournament, season and sponsor caches")]
    public async Task Create_ShouldSaveAndEvict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, _) = await SeedAsync();
        string[] tags = [$"neba:tournaments:{tournament.Id}", $"neba:tournaments:{_season.Id}", "neba:sponsorships"];
        foreach (var tag in tags)
        {
            await _cache.GetOrSetAsync(tag, _ => Task.FromResult("stale"), tags: [tag], token: ct);
        }

        // Act
        var result = await CreateAsync(tournament.Id, Definition());

        // Assert
        result.IsError.ShouldBeFalse();
        var fund = await fixture.CreateDbContext().SidePrizeFunds.Include(f => f.Contributions).SingleAsync(ct);
        fund.Id.ShouldBe(result.Value);
        fund.Contributions.ShouldHaveSingleItem().SponsorId.ShouldBe(_sponsor.Id);
        foreach (var tag in tags)
        {
            (await _cache.GetOrSetAsync(tag, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh", tag);
        }

        _lock.Verify(l => l.Dispose(), Times.Once);
    }

    [Theory(DisplayName = "Create should refuse a fund that cannot be saved")]
    [InlineData("team", "SidePrizeFund.SinglesOnly", TestDisplayName = "Team tournament")]
    [InlineData("sponsor", "SidePrizeFund.SponsorNotFound", TestDisplayName = "Unknown sponsor")]
    [InlineData("name", "SidePrizeFund.DuplicateName", TestDisplayName = "Name taken")]
    [InlineData("tournament", "Tournament.NotFound", TestDisplayName = "Unknown tournament")]
    public async Task Create_ShouldRefuse(string problem, string code)
    {
        // Arrange
        var (tournament, _) = await SeedAsync(problem == "team" ? TournamentType.Doubles : null);
        if (problem == "name")
        {
            (await CreateAsync(tournament.Id, Definition())).IsError.ShouldBeFalse();
        }

        // Act
        var result = await CreateAsync(
            problem == "tournament" ? TournamentId.New() : tournament.Id,
            Definition(sponsorId: problem == "sponsor" ? SponsorId.New() : null));

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "A save should answer busy when the lock is not free")]
    public async Task Create_ShouldReturnBusy()
    {
        // Arrange
        var id = TournamentId.New();
        _locks
            .Setup(l => l.TryAcquireAsync(SidePrizeFundLock.Key(id), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await new CreateSidePrizeFundCommandHandler(db, new SidePrizeFundReader(db), _locks.Object, _cache)
            .HandleAsync(
                new CreateSidePrizeFundCommand { TournamentId = id, Fund = Definition() },
                TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.Busy);
    }

    [Fact(DisplayName = "Edit should change the fund, keeping its own name free")]
    public async Task Edit_ShouldSaveChanges()
    {
        // Arrange
        var (tournament, _) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;

        // Act
        var result = await EditAsync(tournament.Id, fundId, SidePrizeFundDefinitionFactory.Create(
            nebaMoney: 300m, places: SidePrizeFundPlaceDefinitionFactory.Paying(200m, 100m)));

        // Assert
        result.IsError.ShouldBeFalse();
        var fund = await fixture.CreateDbContext().SidePrizeFunds
            .Include(f => f.Contributions).Include(f => f.Places).SingleAsync(TestContext.Current.CancellationToken);
        fund.Contributions.ShouldBeEmpty();
        fund.Places.OrderBy(p => p.Place).Select(p => p.Amount).ShouldBe([200m, 100m]);
    }

    [Theory(DisplayName = "Edit should refuse a fund that cannot be saved")]
    [InlineData("fund", "SidePrizeFund.NotFound", TestDisplayName = "Unknown fund")]
    [InlineData("sponsor", "SidePrizeFund.SponsorNotFound", TestDisplayName = "Unknown sponsor")]
    [InlineData("name", "SidePrizeFund.DuplicateName", TestDisplayName = "Name taken")]
    [InlineData("rule", "SidePrizeFund.PlacesMustEqualMoney", TestDisplayName = "Broken rule")]
    [InlineData("tournament", "Tournament.NotFound", TestDisplayName = "Unknown tournament")]
    public async Task Edit_ShouldRefuse(string problem, string code)
    {
        // Arrange
        var (tournament, _) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;
        (await CreateAsync(tournament.Id, Definition("Senior Fund"))).IsError.ShouldBeFalse();

        var definition = problem switch
        {
            "rule" => SidePrizeFundDefinitionFactory.Create(
                nebaMoney: 300m, places: SidePrizeFundPlaceDefinitionFactory.Paying(100m)),
            "name" => Definition("Senior Fund"),
            "sponsor" => Definition(sponsorId: SponsorId.New()),
            _ => Definition()
        };

        // Act
        var result = await EditAsync(
            problem == "tournament" ? TournamentId.New() : tournament.Id,
            problem == "fund" ? SidePrizeFundId.New() : fundId,
            definition);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "Delete should remove the fund, publish the cash change and succeed when repeated")]
    public async Task Delete_ShouldRemoveAndPublish()
    {
        // Arrange
        var (tournament, youth) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;
        await SaveWinnerAsync(tournament.Id, fundId, youth.Id);
        var published = 0;
        var loaded = (Contributions: 0, Places: 0);
        _publisher
            .Setup(p => p.PublishAndClear(It.IsAny<SidePrizeFund>()))
            .Callback<Neba.Api.Domain.IAggregateRoot>(root =>
            {
                var fund = (SidePrizeFund)root;
                published = fund.DomainEvents.OfType<SidePrizeCashChanged>().Count();
                loaded = (fund.Contributions.Count, fund.Places.Count);
            });

        // Act
        var first = await DeleteAsync(tournament.Id, fundId);
        var again = await DeleteAsync(tournament.Id, fundId);

        // Assert
        first.IsError.ShouldBeFalse();
        again.IsError.ShouldBeFalse();
        published.ShouldBe(1);
        // The audit log only records children that were loaded.
        loaded.ShouldBe((1, 1));
        _publisher.Verify(p => p.PublishAndClear(It.IsAny<SidePrizeFund>()), Times.Once);
        (await fixture.CreateDbContext().SidePrizeFunds.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact(DisplayName = "Delete should succeed for an unknown tournament, whose funds are already gone")]
    public async Task Delete_ShouldSucceed_WhenTournamentUnknown()
    {
        // Arrange

        // Act
        var result = await DeleteAsync(TournamentId.New(), SidePrizeFundId.New());

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "List should give each fund with its winners, suggestions and who can win")]
    public async Task List_ShouldDescribeFunds()
    {
        // Arrange
        var (tournament, youth) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;
        await SaveWinnerAsync(tournament.Id, fundId, youth.Id);

        // Act
        var result = await ListAsync(tournament.Id);

        // Assert
        result.Value.CanSaveWinners.ShouldBeTrue();
        result.Value.TeamSize.ShouldBe(1);
        var fund = result.Value.Funds.ShouldHaveSingleItem();
        fund.Total.ShouldBe(600m);
        fund.Contributions.ShouldHaveSingleItem().SponsorName.ShouldBe(_sponsor.Name);
        var winner = fund.Winners.ShouldHaveSingleItem();
        winner.Name.ShouldBe(youth.Name.ToDisplayName());
        winner.IsEligible.ShouldBeTrue();
        fund.Suggestions.ShouldHaveSingleItem().IsScholarship.ShouldBeTrue();
        fund.Eligible.ShouldHaveSingleItem().StartsAsScholarship.ShouldBeTrue();
        fund.Undecided.ShouldBeEmpty();
    }

    [Fact(DisplayName = "List should give not found for an unknown tournament")]
    public async Task List_ShouldGiveNotFound()
    {
        // Arrange

        // Act
        var result = await ListAsync(TournamentId.New());

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    private async Task<ErrorOr<Updated>> SaveWinnersAsync(
        TournamentId id, SidePrizeFundId fundId, params SidePrizeFundWinnerDefinition[] winners)
    {
        await using var db = fixture.CreateDbContext();

        return await new SaveSidePrizeFundWinnersCommandHandler(db, new SidePrizeFundReader(db), Locks(id), _cache)
            .HandleAsync(
                new SaveSidePrizeFundWinnersCommand { TournamentId = id, FundId = fundId, Winners = winners },
                TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Save winners should replace the fund's winners and clear the season's caches")]
    public async Task SaveWinners_ShouldReplaceAndEvict()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, youth) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;
        var tag = CacheDescriptors.Stats.SeasonTag(_season.Id);
        await _cache.GetOrSetAsync(tag, _ => Task.FromResult("stale"), tags: [tag], token: ct);

        // Act
        var first = await SaveWinnersAsync(
            tournament.Id, fundId, SidePrizeFundWinnerDefinitionFactory.Create(youth.Id, amount: 600m, isScholarship: true));
        var changed = await SaveWinnersAsync(
            tournament.Id, fundId, SidePrizeFundWinnerDefinitionFactory.Create(youth.Id, amount: 400m));

        // Assert
        first.IsError.ShouldBeFalse();
        changed.IsError.ShouldBeFalse();
        var fund = await fixture.CreateDbContext().SidePrizeFunds.Include(f => f.Winners).SingleAsync(ct);
        var winner = fund.Winners.ShouldHaveSingleItem();
        winner.Amount.ShouldBe(400m);
        winner.IsScholarship.ShouldBeFalse();
        (await _cache.GetOrSetAsync(tag, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");

        // Clearing them removes the row.
        (await SaveWinnersAsync(tournament.Id, fundId)).IsError.ShouldBeFalse();
        (await fixture.CreateDbContext().SidePrizeFunds.Include(f => f.Winners).SingleAsync(ct))
            .Winners.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Save winners should refuse what cannot be saved")]
    [InlineData("fund", "SidePrizeFund.NotFound", TestDisplayName = "Unknown fund")]
    [InlineData("tournament", "Tournament.NotFound", TestDisplayName = "Unknown tournament")]
    [InlineData("bowler", "SidePrizeFund.NotInTournament", TestDisplayName = "Bowler without a result")]
    public async Task SaveWinners_ShouldRefuse(string problem, string code)
    {
        // Arrange
        var (tournament, youth) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;

        // Act
        var result = await SaveWinnersAsync(
            problem == "tournament" ? TournamentId.New() : tournament.Id,
            problem == "fund" ? SidePrizeFundId.New() : fundId,
            SidePrizeFundWinnerDefinitionFactory.Create(problem == "bowler" ? BowlerId.New() : youth.Id, amount: 600m));

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    private async Task SeedCacheAsync(string[] tags)
    {
        foreach (var tag in tags)
        {
            await _cache.GetOrSetAsync(tag, _ => Task.FromResult("stale"), tags: [tag], token: TestContext.Current.CancellationToken);
        }
    }

    private async Task ShouldBeEvictedAsync(string[] tags)
    {
        foreach (var tag in tags)
        {
            (await _cache.GetOrSetAsync(tag, _ => Task.FromResult("fresh"), token: TestContext.Current.CancellationToken))
                .ShouldBe("fresh", tag);
        }
    }

    private string[] PublicTags(TournamentId id)
        => [$"neba:tournaments:{id}", $"neba:tournaments:{_season.Id}", "neba:sponsorships"];

    [Theory(DisplayName = "Edit, delete and save winners should answer busy when the lock is not free")]
    [InlineData("edit", TestDisplayName = "Edit")]
    [InlineData("delete", TestDisplayName = "Delete")]
    [InlineData("winners", TestDisplayName = "Save winners")]
    public async Task Writes_ShouldReturnBusy(string write)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = TournamentId.New();
        var fundId = SidePrizeFundId.New();
        _locks
            .Setup(l => l.TryAcquireAsync(SidePrizeFundLock.Key(id), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();

        // Act
        List<Error>? errors = write switch
        {
            "edit" => (await new EditSidePrizeFundCommandHandler(db, _locks.Object, _cache).HandleAsync(
                new EditSidePrizeFundCommand { TournamentId = id, FundId = fundId, Fund = Definition() }, ct)).Errors,
            "delete" => (await new DeleteSidePrizeFundCommandHandler(db, _locks.Object, _cache, _publisher.Object).HandleAsync(
                new DeleteSidePrizeFundCommand { TournamentId = id, FundId = fundId }, ct)).Errors,
            _ => (await new SaveSidePrizeFundWinnersCommandHandler(db, new SidePrizeFundReader(db), _locks.Object, _cache)
                .HandleAsync(
                    new SaveSidePrizeFundWinnersCommand { TournamentId = id, FundId = fundId, Winners = [] }, ct)).Errors
        };

        // Assert
        errors.ShouldHaveSingleItem().ShouldBe(SidePrizeFundErrors.Busy);
    }

    [Theory(DisplayName = "Edit and delete should clear the tournament, season and sponsor caches")]
    [InlineData(true, TestDisplayName = "Edit")]
    [InlineData(false, TestDisplayName = "Delete")]
    public async Task EditAndDelete_ShouldEvict(bool edit)
    {
        // Arrange
        var (tournament, _) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;
        var tags = PublicTags(tournament.Id);
        await SeedCacheAsync(tags);
        _publisher.Setup(p => p.PublishAndClear(It.IsAny<SidePrizeFund>()));

        // Act
        var failed = edit
            ? (await EditAsync(tournament.Id, fundId, Definition("Renamed Fund"))).IsError
            : (await DeleteAsync(tournament.Id, fundId)).IsError;

        // Assert
        failed.ShouldBeFalse();
        await ShouldBeEvictedAsync(tags);
    }

    [Fact(DisplayName = "Save winners should clear the public caches, and keep the stats cache when no cash changed")]
    public async Task SaveWinners_ShouldKeepStatsCache_WhenCashUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, youth) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;
        var winner = SidePrizeFundWinnerDefinitionFactory.Create(youth.Id, amount: 600m);
        (await SaveWinnersAsync(tournament.Id, fundId, winner)).IsError.ShouldBeFalse();
        var tags = PublicTags(tournament.Id);
        await SeedCacheAsync(tags);
        var stats = CacheDescriptors.Stats.SeasonTag(_season.Id);
        await _cache.GetOrSetAsync(stats, _ => Task.FromResult("kept"), tags: [stats], token: ct);

        // Act
        var result = await SaveWinnersAsync(tournament.Id, fundId, winner);

        // Assert
        result.IsError.ShouldBeFalse();
        await ShouldBeEvictedAsync(tags);
        (await _cache.GetOrSetAsync(stats, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("kept");
    }

    [Theory(DisplayName = "List should not offer to save winners or suggest any")]
    [InlineData(false, TestDisplayName = "Tournament not completed")]
    [InlineData(true, TestDisplayName = "Team tournament")]
    public async Task List_ShouldNotOfferWinners(bool team)
    {
        // Arrange
        var (tournament, _) = await SeedAsync();
        (await CreateAsync(tournament.Id, Definition())).IsError.ShouldBeFalse();
        await using (var db = fixture.CreateDbContext())
        {
            var stored = await db.Tournaments.SingleAsync(t => t.Id == tournament.Id, TestContext.Current.CancellationToken);
            if (team)
            {
                db.Entry(stored).Property(t => t.TournamentType).CurrentValue = TournamentType.Doubles;
            }
            else
            {
                db.Entry(stored).Property(t => t.Status).CurrentValue = TournamentStatus.Scheduled;
            }

            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var result = await ListAsync(tournament.Id);

        // Assert
        result.Value.CanSaveWinners.ShouldBeFalse();
        result.Value.TeamSize.ShouldBe(team ? 2 : 1);
        result.Value.Funds.ShouldHaveSingleItem().Suggestions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "List should name a bowler whose record cannot tell, and flag a winner who no longer qualifies")]
    public async Task List_ShouldShowUndecidedAndIneligible()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (tournament, youth) = await SeedAsync();
        var fundId = (await CreateAsync(tournament.Id, Definition())).Value;
        await SaveWinnerAsync(tournament.Id, fundId, youth.Id);
        await using (var db = fixture.CreateDbContext())
        {
            var stored = await db.Bowlers.SingleAsync(b => b.Id == youth.Id, ct);
            db.Entry(stored).Property(b => b.DateOfBirth).CurrentValue = null;
            await db.SaveChangesAsync(ct);
        }

        // Act
        var result = await ListAsync(tournament.Id);

        // Assert
        var fund = result.Value.Funds.ShouldHaveSingleItem();
        fund.Winners.ShouldHaveSingleItem().IsEligible.ShouldBeFalse();
        fund.Eligible.ShouldBeEmpty();
        fund.Undecided.ShouldHaveSingleItem().Name.ShouldBe(youth.Name.ToDisplayName());
    }

    [Fact(DisplayName = "List should read a tournament whose bowling center has closed")]
    public async Task List_ShouldReadClosedCenterTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var center = BowlingCenterFactory.Create(status: BowlingCenterStatus.Closed);
        var tournament = TournamentFactory.Create(
            startDate: Day, endDate: Day, seasonId: _season.Id, bowlingCenterId: center.CertificationNumber);
        _dbContext.AddRange(center, tournament);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await ListAsync(tournament.Id);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Theory(DisplayName = "Names should be unique in any letter case, with wildcards read as text")]
    [InlineData("Youth Fund", "YOUTH FUND", true, TestDisplayName = "Other case")]
    [InlineData("Youth Fund", "Youth_Fund", false, TestDisplayName = "Underscore")]
    [InlineData("100 Club", "1% Club", false, TestDisplayName = "Percent")]
    public async Task Create_ShouldCompareNamesWithoutCase(string first, string second, bool refused)
    {
        // Arrange
        var (tournament, _) = await SeedAsync();
        (await CreateAsync(tournament.Id, Definition(first))).IsError.ShouldBeFalse();

        // Act
        var result = await CreateAsync(tournament.Id, Definition(second));

        // Assert
        result.IsError.ShouldBe(refused);
    }
}