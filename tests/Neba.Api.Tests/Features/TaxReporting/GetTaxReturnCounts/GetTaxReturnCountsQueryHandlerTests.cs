using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxReturnCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxReturnCounts;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetTaxReturnCountsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "Counts should cover rejected and refused returns of the year")]
    public async Task HandleAsync_ShouldCount()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        await TaxFilingSeed.SaveAsync(fixture, [prepare], [TaxReturnFactory.CreateError(prepare, bowlers[0].Id)], ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var counts = await new GetTaxReturnCountsQueryHandler(db)
            .HandleAsync(new GetTaxReturnCountsQuery(TaxForm.Misc1099, TaxFilingSeed.Year), ct);

        // Assert
        counts.ShouldBe(new TaxReturnCountsDto(0, 1, 0));
    }
}
