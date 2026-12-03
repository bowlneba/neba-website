using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ResendBowlerAddress;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Bowlers.ResendBowlerAddress;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class ResendBowlerAddressCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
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

    private static readonly DateTimeOffset RetryAt = BowlerAddressSeed.Now + TimeSpan.FromMinutes(5);

    private static Bowler Sending(SoftwareAddressStatus? status, DateTimeOffset statusAt)
        => BowlerFactory.Create(
            legacyId: BowlerFactory.ValidSoftwareLegacyId,
            address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates),
            softwareAddressStatus: status,
            softwareAddressStatusAt: statusAt);

    private async Task<ErrorOr<Success>> HandleAsync(BowlerId id)
    {
        await using var context = CreateHandlerContext();
        var handler = new ResendBowlerAddressCommandHandler(
            context, _writeBack.Object, new FakeTimeProvider(RetryAt),
            NullLogger<ResendBowlerAddressCommandHandler>.Instance);

        return await handler.HandleAsync(
            ResendBowlerAddressCommandFactory.Create(bowlerId: id), TestContext.Current.CancellationToken);
    }

    public static TheoryData<string, DateTimeOffset> Retryable => new()
    {
        { "Failed", RetryAt },
        { "Pending", RetryAt - Bowler.PendingSendCutoff - TimeSpan.FromSeconds(1) }
    };

    [Theory(DisplayName = "A failed or stale send should be queued again")]
    [MemberData(nameof(Retryable))]
    public async Task HandleAsync_ShouldQueueAgain(string status, DateTimeOffset statusAt)
    {
        // Arrange
        var bowler = await SeedAsync(Sending(SoftwareAddressStatus.FromName(status), statusAt));
        _writeBack.Setup(w => w.IsEnabled).Returns(true);
        ExpectPublish();

        // Act
        var result = await HandleAsync(bowler.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await ReadAsync(bowler.Id);
        saved.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Pending);
        saved.SoftwareAddressStatusAt.ShouldBe(RetryAt);
        _published.ShouldHaveSingleItem().ShouldBe(new BowlerAddressSendRequested { BowlerId = bowler.Id });
    }

    public static TheoryData<string?, DateTimeOffset, bool> NotRetryable => new()
    {
        { null, RetryAt, true },
        { "Pending", RetryAt - Bowler.PendingSendCutoff, true },
        { "TooLong", RetryAt, true },
        { "ChangedInSoftware", RetryAt, true },
        { "Failed", RetryAt, false }
    };

    [Theory(DisplayName = "Any other state, or write-back off, should be refused and change nothing")]
    [MemberData(nameof(NotRetryable))]
    public async Task HandleAsync_ShouldReturnConflict_WhenNotRetryable(
        string? status, DateTimeOffset statusAt, bool writeBackEnabled)
    {
        // Arrange
        var bowler = await SeedAsync(Sending(status is null ? null : SoftwareAddressStatus.FromName(status), statusAt));
        _writeBack.Setup(w => w.IsEnabled).Returns(writeBackEnabled);

        // Act
        var result = await HandleAsync(bowler.Id);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.AddressSendNotRetryable);
        var saved = await ReadAsync(bowler.Id);
        saved.Version.ShouldBe(bowler.Version);
    }

    [Fact(DisplayName = "A change between the load and the save should be refused")]
    public async Task HandleAsync_ShouldReturnConflict_WhenRowChangesDuringSave()
    {
        // Arrange
        var bowler = await SeedAsync(Sending(SoftwareAddressStatus.Failed, RetryAt));
        _writeBack.Setup(w => w.IsEnabled)
            .Callback(() => ChangeElsewhere(bowler.Id))
            .Returns(true);

        // Act
        var result = await HandleAsync(bowler.Id);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.AddressConcurrentChange);
        (await ReadAsync(bowler.Id)).SoftwareAddressStatus.ShouldBeNull();
    }

    [Theory(DisplayName = "A deceased or unknown bowler should be not found")]
    [InlineData(true, TestDisplayName = "Deceased")]
    [InlineData(false, TestDisplayName = "Unknown")]
    public async Task HandleAsync_ShouldReturnNotFound(bool deceased)
    {
        // Arrange
        var id = deceased ? (await SeedAsync(BowlerFactory.Create(isDeceased: true))).Id : BowlerId.New();

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }
}
