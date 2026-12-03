using ErrorOr;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.Api.Geography;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Bowlers.SaveBowlerAddress;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class SaveBowlerAddressCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly FakeLogger<SaveBowlerAddressCommandHandler> _logger = new();
    private readonly List<IDomainEvent> _published = [];
    private readonly Mock<IDomainEventPublisher> _publisher = new(MockBehavior.Strict);
    private readonly Mock<ISoftwareAddressWriteBack> _writeBack = new(MockBehavior.Strict);

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private void ExpectPublish()
        => _publisher.Setup(p => p.PublishAndClear(It.IsAny<IAggregateRoot>()))
            .Callback<IAggregateRoot>(aggregate =>
            {
                _published.AddRange(aggregate.DomainEvents);
                aggregate.ClearDomainEvents();
            });

    private AppDbContext CreateHandlerContext()
        => fixture.CreateDbContext(new DomainEventDispatcherInterceptor(_publisher.Object));

    private async Task<Bowler> SeedAsync(Bowler bowler)
    {
        await _dbContext.Bowlers.AddAsync(bowler, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return bowler;
    }

    private async Task<Bowler> ReadAsync(BowlerId id)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Bowlers.SingleAsync(bowler => bowler.Id == id, TestContext.Current.CancellationToken);
    }

    // Another writer, used to move the row between the handler's load and its save.
    private void ChangeElsewhere(BowlerId id)
    {
        using var context = fixture.CreateDbContext();
        context.Bowlers.Single(bowler => bowler.Id == id)
            .ChangeAddress(AddressFactory.CreateUsAddress(street: "9 Elsewhere Ave"));
        context.SaveChanges();
    }

    private readonly FakeTimeProvider _clock = new(BowlerAddressSeed.Now);
    private readonly EphemeralDataProtectionProvider _dataProtection = new();

    private AddressMatchProtector CreateProtector()
        => new(_dataProtection, _clock, NullLogger<AddressMatchProtector>.Instance);

    private static Address Match()
        => AddressFactory.CreateUsAddress(street: "55 Verified Way", coordinates: AddressFactory.ValidCoordinates);

    private async Task<ErrorOr<Updated>> HandleAsync(SaveBowlerAddressCommand command, IAddressMatchProtector? protector = null)
    {
        await using var context = CreateHandlerContext();
        var handler = new SaveBowlerAddressCommandHandler(
            context, protector ?? CreateProtector(), _writeBack.Object, _clock,
            _logger);

        return await handler.HandleAsync(command, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "A picked match should be saved verified with the unit and queued for the software")]
    public async Task HandleAsync_ShouldSaveMatchAndQueueSend()
    {
        // Arrange
        var bowler = await SeedAsync(BowlerFactory.Create(legacyId: BowlerFactory.ValidSoftwareLegacyId));
        _writeBack.Setup(w => w.IsEnabled).Returns(true);
        ExpectPublish();

        // Act
        var result = await HandleAsync(SaveBowlerAddressCommandFactory.Create(
            bowlerId: bowler.Id, version: bowler.Version, unit: " 2B ", matchToken: CreateProtector().Protect(Match())));

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await ReadAsync(bowler.Id);
        saved.Address.ShouldBe(Match() with { Unit = "2B" });
        saved.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Pending);
        saved.SoftwareAddressStatusAt.ShouldBe(BowlerAddressSeed.Now);
        _published.ShouldHaveSingleItem().ShouldBe(new BowlerAddressSendRequested { BowlerId = bowler.Id });
    }

    [Theory(DisplayName = "A match that cannot be sent should be saved without queuing a send")]
    [InlineData(false, 100_001, TestDisplayName = "Write-back off")]
    [InlineData(true, null, TestDisplayName = "Not in the software")]
    public async Task HandleAsync_ShouldNotQueueSend_WhenNotEligible(bool writeBackEnabled, int? legacyId)
    {
        // Arrange
        var bowler = await SeedAsync(BowlerFactory.Create(legacyId: legacyId));
        _writeBack.Setup(w => w.IsEnabled).Returns(writeBackEnabled);

        // Act
        var result = await HandleAsync(SaveBowlerAddressCommandFactory.Create(
            bowlerId: bowler.Id, version: bowler.Version, matchToken: CreateProtector().Protect(Match())));

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await ReadAsync(bowler.Id);
        saved.Address.ShouldBe(Match());
        saved.SoftwareAddressStatus.ShouldBeNull();
    }

    [Fact(DisplayName = "A typed address should be saved unverified with its unit and mark")]
    public async Task HandleAsync_ShouldSaveTypedAddress()
    {
        // Arrange
        var bowler = await SeedAsync(BowlerFactory.Create(legacyId: BowlerFactory.ValidSoftwareLegacyId));

        // Act
        var result = await HandleAsync(SaveBowlerAddressCommandFactory.Create(
            bowlerId: bowler.Id, version: bowler.Version, unit: "2B", cannotBeVerified: true,
            typed: TypedBowlerAddressFactory.Create()));

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await ReadAsync(bowler.Id);
        saved.Address.ShouldBe(AddressFactory.CreateUsAddress(unit: "2B"));
        saved.AddressCannotBeVerified.ShouldBeTrue();
        saved.SoftwareAddressStatus.ShouldBeNull();
    }

    [Fact(DisplayName = "An old version should be refused and write nothing")]
    public async Task HandleAsync_ShouldReturnConflict_WhenVersionIsStale()
    {
        // Arrange
        var bowler = await SeedAsync(BowlerFactory.Create());

        // Act
        var result = await HandleAsync(SaveBowlerAddressCommandFactory.Create(
            bowlerId: bowler.Id, version: bowler.Version + 1, typed: TypedBowlerAddressFactory.Create()));

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.AddressConcurrentChange);
        (await ReadAsync(bowler.Id)).Address.ShouldBeNull();
    }

    [Fact(DisplayName = "A change between the load and the save should be refused and keep the other change")]
    public async Task HandleAsync_ShouldReturnConflict_WhenRowChangesDuringSave()
    {
        // Arrange
        var bowler = await SeedAsync(BowlerFactory.Create());
        var protector = new Mock<IAddressMatchProtector>(MockBehavior.Strict);
        protector.Setup(p => p.Unprotect(SaveBowlerAddressInputFactory.ValidMatchToken))
            .Callback(() => ChangeElsewhere(bowler.Id))
            .Returns(Match());
        _writeBack.Setup(w => w.IsEnabled).Returns(false);

        // Act
        var result = await HandleAsync(
            SaveBowlerAddressCommandFactory.Create(bowlerId: bowler.Id, version: bowler.Version), protector.Object);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("changed while its address was being saved");
        result.FirstError.ShouldBe(BowlerErrors.AddressConcurrentChange);
        (await ReadAsync(bowler.Id)).Address.ShouldNotBeNull().Street.ShouldBe("9 Elsewhere Ave");
    }

    [Theory(DisplayName = "A bad or expired match token should be refused and write nothing")]
    [InlineData(false, TestDisplayName = "Not a token")]
    [InlineData(true, TestDisplayName = "Expired")]
    public async Task HandleAsync_ShouldRefuseBadToken(bool expired)
    {
        // Arrange
        var bowler = await SeedAsync(BowlerFactory.Create());
        var token = expired ? CreateProtector().Protect(Match()) : "not-a-token";
        _clock.Advance(TimeSpan.FromHours(1));

        // Act
        var result = await HandleAsync(
            SaveBowlerAddressCommandFactory.Create(bowlerId: bowler.Id, version: bowler.Version, matchToken: token));

        // Assert
        result.FirstError.ShouldBe(AddressErrors.MatchNotValid);
        (await ReadAsync(bowler.Id)).Address.ShouldBeNull();
    }

    [Fact(DisplayName = "An invalid typed address should be refused and write nothing")]
    public async Task HandleAsync_ShouldRefuseInvalidTypedAddress()
    {
        // Arrange
        var bowler = await SeedAsync(BowlerFactory.Create());

        // Act
        var result = await HandleAsync(SaveBowlerAddressCommandFactory.Create(
            bowlerId: bowler.Id, version: bowler.Version, typed: TypedBowlerAddressFactory.Create(postalCode: "abc")));

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.Validation);
        (await ReadAsync(bowler.Id)).Address.ShouldBeNull();
    }

    [Theory(DisplayName = "A deceased or unknown bowler should be not found")]
    [InlineData(true, TestDisplayName = "Deceased")]
    [InlineData(false, TestDisplayName = "Unknown")]
    public async Task HandleAsync_ShouldReturnNotFound(bool deceased)
    {
        // Arrange
        var id = deceased ? (await SeedAsync(BowlerFactory.Create(isDeceased: true))).Id : BowlerId.New();

        // Act
        var result = await HandleAsync(
            SaveBowlerAddressCommandFactory.Create(bowlerId: id, typed: TypedBowlerAddressFactory.Create()));

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }
}