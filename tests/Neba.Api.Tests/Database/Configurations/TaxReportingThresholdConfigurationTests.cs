using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
[Collection<AppDbContextFixture>]
public sealed class TaxReportingThresholdConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private async Task InsertAsync(int taxYear, decimal amount, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand("INSERT INTO financial.tax_reporting_thresholds (tax_year, amount) VALUES (@year, @amount)", connection);
        command.Parameters.AddWithValue("year", taxYear);
        command.Parameters.AddWithValue(nameof(amount), amount);
        await command.ExecuteNonQueryAsync(ct);
    }

    [Fact(DisplayName = "The 2025 and 2026 thresholds should be present after a reset")]
    public async Task Thresholds_ShouldBeSeeded_AfterReset()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();

        // Act
        var thresholds = await context.Set<TaxReportingThreshold>().AsNoTracking().OrderBy(t => t.TaxYear).ToListAsync(ct);

        // Assert
        thresholds.Select(t => (t.TaxYear, t.Amount)).ShouldBe([(2025, 600m), (2026, 2000m)]);
    }

    [Fact(DisplayName = "The tax year key should never be generated")]
    public async Task TaxYear_ShouldNotBeGenerated()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();

        // Act
        var column = await context.Database
            .SqlQueryRaw<string>(
                "SELECT is_identity || ':' || coalesce(column_default, 'none') AS \"Value\" FROM information_schema.columns WHERE table_schema = 'financial' AND table_name = 'tax_reporting_thresholds' AND column_name = 'tax_year'")
            .SingleAsync(ct);

        // Assert
        column.ShouldBe("NO:none");
    }

    [Theory(DisplayName = "The database should refuse a year outside 2000 to 2100")]
    [InlineData(1999, TestDisplayName = "Before 2000")]
    [InlineData(2101, TestDisplayName = "After 2100")]
    public async Task Database_ShouldRefuseYear_WhenOutOfRange(int year)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => InsertAsync(year, 600m, ct));

        // Assert
        exception.ConstraintName.ShouldBe("ck_tax_reporting_thresholds_tax_year_range");
    }

    [Theory(DisplayName = "The database should refuse an amount of zero or less")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public async Task Database_ShouldRefuseAmount_WhenNotPositive(int amount)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => InsertAsync(2099, amount, ct));

        // Assert
        exception.ConstraintName.ShouldBe("ck_tax_reporting_thresholds_amount_positive");
    }
}