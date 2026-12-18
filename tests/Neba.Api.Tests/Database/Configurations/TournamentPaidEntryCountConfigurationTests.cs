using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

// TEMPORARY: remove when registrations move to the website.
[IntegrationTest]
[Component("Tournaments")]
public sealed class TournamentPaidEntryCountConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory(DisplayName = "The paid entry count and its copy time should read back, or both stay null")]
    [InlineData(48, TestDisplayName = "Stored count")]
    [InlineData(null, TestDisplayName = "Not copied")]
    public async Task Save_ShouldRoundTrip(int? count)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);

        // Act
        await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 6, 14), ct, type: TournamentType.Baker, paidEntryCount: count);
        await using var db = fixture.CreateDbContext();
        var saved = await db.Tournaments.SingleAsync(ct);

        // Assert
        saved.PaidEntryCount.ShouldBe(count);
        saved.PaidEntryCountCopiedAtUtc.ShouldBe(count is null ? null : TournamentFactory.ValidPaidEntryCountCopiedAt);
    }

    [Fact(DisplayName = "A negative paid entry count should be refused")]
    public async Task Save_ShouldRefuseNegativeCount()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 6, 14), ct, type: TournamentType.Baker);
        await using var db = fixture.CreateDbContext();

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(
            () => db.Database.ExecuteSqlRawAsync("UPDATE app.tournaments SET paid_entry_count = -1", ct));

        // Assert
        exception.ConstraintName.ShouldBe("ck_tournaments_paid_entry_count_nonnegative");
    }
}
