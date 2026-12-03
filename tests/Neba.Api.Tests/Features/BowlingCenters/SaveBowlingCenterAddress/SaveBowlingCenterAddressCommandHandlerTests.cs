using ErrorOr;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Caching;
using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.ListBowlingCenters;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Geography;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.BowlingCenters.SaveBowlingCenterAddress;

[IntegrationTest]
[Component("BowlingCenters")]
[Collection<AppDbContextFixture>]
public sealed class SaveBowlingCenterAddressCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly FakeLogger<SaveBowlingCenterAddressCommandHandler> _logger = new();
    private readonly FusionCache _cache = new(new FusionCacheOptions());
    private readonly EphemeralDataProtectionProvider _dataProtection = new();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
        _cache.Dispose();
    }

    private AddressMatchProtector CreateProtector()
        => new(_dataProtection, TimeProvider.System, NullLogger<AddressMatchProtector>.Instance);

    private static Address Match()
        => AddressFactory.CreateUsAddress(street: "55 Verified Way", city: "Woburn", coordinates: AddressFactory.ValidCoordinates);

    private async Task<BowlingCenter> SeedAsync(BowlingCenter center)
    {
        await _dbContext.BowlingCenters.AddAsync(center, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return center;
    }

    private async Task<BowlingCenter> ReadAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.BowlingCenters
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private async Task<ErrorOr<Updated>> HandleAsync(
        SaveBowlingCenterAddressCommand command, IAddressMatchProtector? protector = null)
    {
        await using var context = fixture.CreateDbContext();
        var handler = new SaveBowlingCenterAddressCommandHandler(
            context, protector ?? CreateProtector(), _cache,
            _logger);

        return await handler.HandleAsync(command, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "A picked match should be saved with the unit, also on a closed center")]
    public async Task HandleAsync_ShouldSaveMatch()
    {
        // Arrange
        var center = await SeedAsync(BowlingCenterFactory.Create(status: BowlingCenterStatus.Closed));

        // Act
        var result = await HandleAsync(SaveBowlingCenterAddressCommandFactory.Create(
            version: center.Version, unit: " 2B ", matchToken: CreateProtector().Protect(Match())));

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadAsync()).Address.ShouldBe(Match() with { Unit = "2B" });
    }

    [Fact(DisplayName = "A saved address should show on the cached public list")]
    public async Task HandleAsync_ShouldEvictThePublicList()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var center = await SeedAsync(BowlingCenterFactory.Create());
        await using var readContext = fixture.CreateDbContext();
        await using var services = new ServiceCollection().BuildServiceProvider();
        var list = new CachedQueryHandlerDecorator<ListBowlingCentersQuery, IReadOnlyCollection<BowlingCenterSummaryDto>>(
            new ListBowlingCentersQueryHandler(readContext),
            _cache,
            NullLogger<CachedQueryHandlerDecorator<ListBowlingCentersQuery, IReadOnlyCollection<BowlingCenterSummaryDto>>>.Instance,
            services);
        var before = await list.HandleAsync(new ListBowlingCentersQuery(), ct);

        // Act
        await HandleAsync(SaveBowlingCenterAddressCommandFactory.Create(
            version: center.Version, matchToken: CreateProtector().Protect(Match())));
        var after = await list.HandleAsync(new ListBowlingCentersQuery(), ct);

        // Assert
        before.ShouldHaveSingleItem().Address.City.ShouldBe(AddressFactory.ValidCity);
        after.ShouldHaveSingleItem().Address.City.ShouldBe("Woburn");
    }

    [Fact(DisplayName = "An old version should be refused and write nothing")]
    public async Task HandleAsync_ShouldReturnConflict_WhenVersionIsStale()
    {
        // Arrange
        var center = await SeedAsync(BowlingCenterFactory.Create());

        // Act
        var result = await HandleAsync(SaveBowlingCenterAddressCommandFactory.Create(
            version: center.Version + 1, matchToken: CreateProtector().Protect(Match())));

        // Assert
        result.FirstError.ShouldBe(BowlingCenterErrors.AddressConcurrentChange);
        (await ReadAsync()).Address.Street.ShouldBe(AddressFactory.ValidStreet);
    }

    [Fact(DisplayName = "A change between the load and the save should be refused and keep the other change")]
    public async Task HandleAsync_ShouldReturnConflict_WhenRowChangesDuringSave()
    {
        // Arrange
        var center = await SeedAsync(BowlingCenterFactory.Create());
        var protector = new Mock<IAddressMatchProtector>(MockBehavior.Strict);
        protector.Setup(p => p.Unprotect(SaveBowlingCenterAddressInputFactory.ValidMatchToken))
            .Callback(() =>
            {
                using var other = fixture.CreateDbContext();
                other.BowlingCenters.Single().VerifyAddress(
                    AddressFactory.CreateUsAddress(street: "9 Elsewhere Ave", coordinates: AddressFactory.ValidCoordinates));
                other.SaveChanges();
            })
            .Returns(Match());

        // Act
        var result = await HandleAsync(
            SaveBowlingCenterAddressCommandFactory.Create(version: center.Version), protector.Object);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("changed while its address was being saved");
        result.FirstError.ShouldBe(BowlingCenterErrors.AddressConcurrentChange);
        (await ReadAsync()).Address.Street.ShouldBe("9 Elsewhere Ave");
    }

    [Fact(DisplayName = "A bad match token should be refused and write nothing")]
    public async Task HandleAsync_ShouldRefuseBadToken()
    {
        // Arrange
        var center = await SeedAsync(BowlingCenterFactory.Create());

        // Act
        var result = await HandleAsync(
            SaveBowlingCenterAddressCommandFactory.Create(version: center.Version, matchToken: "not-a-token"));

        // Assert
        result.FirstError.ShouldBe(AddressErrors.MatchNotValid);
        (await ReadAsync()).Address.Street.ShouldBe(AddressFactory.ValidStreet);
    }

    [Fact(DisplayName = "A Canadian match should be refused and write nothing")]
    public async Task HandleAsync_ShouldRefuseCanadianMatch()
    {
        // Arrange
        var center = await SeedAsync(BowlingCenterFactory.Create());
        var canadian = AddressFactory.CreateCanadianAddress(coordinates: AddressFactory.ValidCoordinates);

        // Act
        var result = await HandleAsync(SaveBowlingCenterAddressCommandFactory.Create(
            version: center.Version, matchToken: CreateProtector().Protect(canadian)));

        // Assert
        result.FirstError.ShouldBe(BowlingCenterErrors.AddressMustBeInUnitedStates);
        (await ReadAsync()).Address.Street.ShouldBe(AddressFactory.ValidStreet);
    }

    [Fact(DisplayName = "An unknown center should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange

        // Act
        var result = await HandleAsync(SaveBowlingCenterAddressCommandFactory.Create(certificationNumber: "99999"));

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }
}