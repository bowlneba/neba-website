using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxFiling;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxFiling;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetTaxFilingQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "A Prepare should list its own rows, not the old ones it discarded")]
    public async Task HandleAsync_ShouldListOwnResults()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        await TaxFilingSeed.SaveAsync(fixture, [prepare], [TaxReturnFactory.CreateError(prepare, bowlers[0].Id)], ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await new GetTaxFilingQueryHandler(db).HandleAsync(new GetTaxFilingQuery(prepare.Id), ct);

        // Assert
        var row = result.Value.Returns.ShouldHaveSingleItem();
        row.BowlerName.ShouldBe("Archer, Ann");
        row.ErrorCode.ShouldBe("F00-000001");
    }

    [Fact(DisplayName = "A filing that is not there should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();
        var id = TaxFilingId.New();

        // Act
        var result = await new GetTaxFilingQueryHandler(db).HandleAsync(new GetTaxFilingQuery(id), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.NotFound(id));
    }
}
