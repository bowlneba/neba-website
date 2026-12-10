using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class SsnOnFileTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<(Bowler WithSsn, Bowler WithoutSsn)> SeedAsync(CancellationToken ct)
    {
        var withSsn = BowlerFactory.Create();
        var withoutSsn = BowlerFactory.Create();
        await using var db = fixture.CreateDbContext();
        db.Bowlers.AddRange(withSsn, withoutSsn);
        db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(withSsn.Id, "923456781"));
        await db.SaveChangesAsync(ct);

        return (withSsn, withoutSsn);
    }

    [Fact(DisplayName = "BowlerIds should return only bowlers who have a bowler_ssns row")]
    public async Task BowlerIds_ShouldReturnOnlyBowlersWithARow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (withSsn, _) = await SeedAsync(ct);
        await using var db = fixture.CreateDbContext();
        var ssnOnFile = new SsnOnFile(db);

        // Act
        var ids = await ssnOnFile.BowlerIds.ToListAsync(ct);

        // Assert
        ids.ShouldBe([withSsn.Id]);
    }

    [Fact(DisplayName = "BowlerIds should never name ssn_encrypted or ssn_hash in its SQL")]
    public async Task BowlerIds_ShouldNotNameSsnColumns()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(ct);
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var ssnOnFile = new SsnOnFile(db);

        // Act
        await ssnOnFile.BowlerIds.ToListAsync(ct);

        // Assert
        var sql = capture.Commands.ShouldHaveSingleItem();
        sql.ShouldContain("bowler_ssns", Case.Insensitive);
        sql.ShouldNotContain("ssn_encrypted", Case.Insensitive);
        sql.ShouldNotContain("ssn_hash", Case.Insensitive);
    }
}
