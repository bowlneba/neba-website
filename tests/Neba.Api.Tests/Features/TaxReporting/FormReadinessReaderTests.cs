using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class FormReadinessReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Theory(DisplayName = "The 1099-NEC should be ready only when the year's pay is marked complete")]
    [InlineData(2026, true, TestDisplayName = "Marked")]
    [InlineData(2025, false, TestDisplayName = "Another year marked")]
    public async Task IsReadyAsync_ShouldFollowPayCompletion(int markedYear, bool expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using (var seed = fixture.CreateDbContext())
        {
            seed.TaxPayYears.Add(TaxPayYearFactory.Create(taxYear: markedYear));
            await seed.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var ready = await TaxFilingSeed.Readiness(db).IsReadyAsync(TaxForm.Nec1099, 2026, ct);

        // Assert
        ready.ShouldBe(expected);
    }

    [Theory(DisplayName = "The 1099-MISC should follow the year's readiness checks, not the pay mark")]
    [InlineData(true, TestDisplayName = "Results recorded")]
    [InlineData(false, TestDisplayName = "Results missing")]
    public async Task IsReadyAsync_ShouldFollowYearReadiness(bool recorded)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.OneBowlerAsync(fixture, ct);

        if (!recorded)
        {
            await using var change = fixture.CreateDbContext();
            await change.Tournaments.ExecuteUpdateAsync(
                set => set.SetProperty(t => t.ResultsRecordedAt, (DateTimeOffset?)null), ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var ready = await TaxFilingSeed.Readiness(db).IsReadyAsync(TaxForm.Misc1099, TaxFilingSeed.Year, ct);

        // Assert
        ready.ShouldBe(recorded);
    }
}
