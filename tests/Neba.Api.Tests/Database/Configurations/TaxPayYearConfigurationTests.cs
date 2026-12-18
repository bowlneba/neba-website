using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxPayYearConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "A completion mark should read back")]
    public async Task Save_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var mark = TaxPayYearFactory.Create();

        await using (var write = fixture.CreateDbContext())
        {
            write.TaxPayYears.Add(mark);
            await write.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var saved = await db.TaxPayYears.SingleAsync(ct);

        // Assert
        saved.ShouldSatisfyAllConditions(
            () => saved.TaxYear.ShouldBe(mark.TaxYear),
            () => saved.CompletedBy.ShouldBe(mark.CompletedBy),
            () => saved.CompletedByName.ShouldBe(mark.CompletedByName),
            () => saved.CompletedAtUtc.ShouldBe(mark.CompletedAtUtc));
    }

    [Fact(DisplayName = "A second mark for the same year should be refused")]
    public async Task Save_ShouldRefuseSecondMark()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using (var first = fixture.CreateDbContext())
        {
            first.TaxPayYears.Add(TaxPayYearFactory.Create());
            await first.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();
        db.TaxPayYears.Add(TaxPayYearFactory.Create());

        // Act
        Task act() => db.SaveChangesAsync(ct);

        // Assert
        await Should.ThrowAsync<UniqueConstraintException>(act);
    }
}
