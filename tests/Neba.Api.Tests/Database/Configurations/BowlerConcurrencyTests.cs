using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class BowlerConcurrencyTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly BowlerId _bowlerId = BowlerId.New();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        await using var context = fixture.CreateDbContext();
        context.Bowlers.Add(BowlerFactory.Create(id: _bowlerId));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private async Task<uint> ReadVersionAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.Bowlers
            .Where(bowler => bowler.Id == _bowlerId)
            .Select(bowler => bowler.Version)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "A second save from an old read should be refused")]
    public async Task SaveChanges_ShouldThrow_WhenBowlerWasSavedElsewhere()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        var fromFirst = await first.Bowlers.SingleAsync(bowler => bowler.Id == _bowlerId, ct);
        var fromSecond = await second.Bowlers.SingleAsync(bowler => bowler.Id == _bowlerId, ct);
        fromFirst.ChangeAddress(AddressFactory.CreateUsAddress(street: "1 First St"));
        fromSecond.ChangeAddress(AddressFactory.CreateUsAddress(street: "2 Second St"));
        await first.SaveChangesAsync(ct);

        // Act
        var act = () => second.SaveChangesAsync(ct);

        // Assert
        await Should.ThrowAsync<DbUpdateConcurrencyException>(act);
    }

    [Fact(DisplayName = "Saving the bowler should move its version, so an old page version can be told apart")]
    public async Task SaveChanges_ShouldMoveVersion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pageVersion = await ReadVersionAsync();
        await using var context = fixture.CreateDbContext();
        var bowler = await context.Bowlers.SingleAsync(b => b.Id == _bowlerId, ct);
        bowler.ChangeAddress(AddressFactory.CreateUsAddress());

        // Act
        await context.SaveChangesAsync(ct);

        // Assert
        var saved = await ReadVersionAsync();
        saved.ShouldNotBe(pageVersion);
        bowler.Version.ShouldBe(saved);
    }

    [Fact(DisplayName = "ExecuteUpdate on the row should move the version")]
    public async Task ExecuteUpdate_ShouldMoveVersion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var before = await ReadVersionAsync();
        await using var context = fixture.CreateDbContext();

        // Act
        await context.Bowlers
            .Where(bowler => bowler.Id == _bowlerId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(bowler => bowler.UsbcId, "1234-56789"), ct);

        // Assert
        (await ReadVersionAsync()).ShouldNotBe(before);
    }

    [Fact(DisplayName = "Hand-written SQL on the row should move the version")]
    public async Task RawSql_ShouldMoveVersion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var before = await ReadVersionAsync();

        // Act
        await ConflictInjectingInterceptor.TouchBowlerAsync(fixture.ConnectionString, _bowlerId, ct);

        // Assert
        (await ReadVersionAsync()).ShouldNotBe(before);
    }

    [Fact(DisplayName = "Adding a membership after the bowler row changed should succeed and leave the version alone")]
    public async Task SaveChanges_ShouldAddMembership_WhenBowlerRowChanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var bowler = await context.Bowlers.Include(b => b.Memberships).SingleAsync(b => b.Id == _bowlerId, ct);
        await ConflictInjectingInterceptor.TouchBowlerAsync(fixture.ConnectionString, _bowlerId, ct);
        var touched = await ReadVersionAsync();
        bowler.AddLegacyMembership(
            1, MembershipType.FromLegacyId(1), 50m, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)).IsError.ShouldBeFalse();

        // Act
        await context.SaveChangesAsync(ct);

        // Assert
        (await ReadVersionAsync()).ShouldBe(touched);
    }
}
