using Neba.Api.Features.Fines.GetFineCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.GetFineCounts;

[IntegrationTest]
[Component("Fines")]
public sealed class GetFineCountsQueryHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    [Fact(DisplayName = "The count should hold the unpaid fines from any year")]
    public async Task HandleAsync_ShouldCountUnpaid()
    {
        // Arrange
        var old = await SeedTournamentAsync(new DateOnly(2026, 1, 10));
        var recent = await SeedTournamentAsync(new DateOnly(2027, 1, 9));
        var bowler = await SeedBowlerAsync("Adams");
        await SaveAsync(
            Fine(bowler, old),
            Fine(bowler, recent),
            BowlerFineFactory.CreateWaived(Fine(bowler, recent)),
            BowlerFineFactory.CreatePaid(Fine(bowler, recent), recent.StartDate, recent.Id));

        // Act
        var result = await new GetFineCountsQueryHandler(DbContext)
            .HandleAsync(new GetFineCountsQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.Unpaid.ShouldBe(2);
    }
}
