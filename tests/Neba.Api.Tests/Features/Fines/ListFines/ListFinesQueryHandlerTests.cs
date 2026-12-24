using Neba.Api.Features.Fines;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.ListFines;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.ListFines;

[IntegrationTest]
[Component("Fines")]
public sealed class ListFinesQueryHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    private async Task<List<BowlerFine>> SeedYearsAsync()
    {
        var oldYear = await SeedTournamentAsync(new DateOnly(2026, 1, 10));
        var december = await SeedTournamentAsync(new DateOnly(2026, 12, 12));
        var january = await SeedTournamentAsync(new DateOnly(2027, 1, 9));

        var oldPaid = BowlerFineFactory.CreatePaid(
            Fine(await SeedBowlerAsync("Adams"), oldYear), oldYear.StartDate, oldYear.Id);
        var oldUnpaid = Fine(await SeedBowlerAsync("Baker"), oldYear);
        var paidNextYear = BowlerFineFactory.CreatePaid(
            Fine(await SeedBowlerAsync("Cole"), december), january.StartDate, january.Id);
        var waived = BowlerFineFactory.CreateWaived(Fine(await SeedBowlerAsync("Dunn"), january));
        await SaveAsync(oldPaid, oldUnpaid, paidNextYear, waived);

        return [oldPaid, oldUnpaid, paidNextYear, waived];
    }

    private async Task<PagedResult<BowlerFineDto>> ListAsync(int year, FineStatus? status = null, int page = 1, int pageSize = 25)
        => await new ListFinesQueryHandler(DbContext).HandleAsync(
            new ListFinesQuery { Year = year, Status = status, Page = page, PageSize = pageSize },
            TestContext.Current.CancellationToken);

    [Fact(DisplayName = "A year should hold the fines given or paid in it and every unpaid one")]
    public async Task HandleAsync_ShouldKeepTheYearAndAllUnpaid()
    {
        // Arrange
        var fines = await SeedYearsAsync();
        var (oldPaid, oldUnpaid, paidNextYear, waived) = (fines[0], fines[1], fines[2], fines[3]);

        // Act
        var givenYear = await ListAsync(2026);
        var paidYear = await ListAsync(2027);
        var emptyYear = await ListAsync(2030);

        // Assert
        givenYear.Items.Select(fine => fine.Id).ShouldBe([oldPaid.Id, oldUnpaid.Id, paidNextYear.Id], ignoreOrder: true);
        paidYear.Items.Select(fine => fine.Id).ShouldBe([oldUnpaid.Id, paidNextYear.Id, waived.Id], ignoreOrder: true);
        emptyYear.Items.Select(fine => fine.Id).ShouldBe([oldUnpaid.Id]);
    }

    [Fact(DisplayName = "The status filter and paging should narrow the year, counting every match")]
    public async Task HandleAsync_ShouldFilterAndPage()
    {
        // Arrange
        var fines = await SeedYearsAsync();

        // Act
        var paid = await ListAsync(2026, FineStatus.Paid);
        var second = await ListAsync(2027, page: 2, pageSize: 2);

        // Assert
        paid.Items.Select(fine => fine.Id).ShouldBe([fines[2].Id, fines[0].Id]);
        second.TotalItems.ShouldBe(3);
        second.Items.Count.ShouldBe(1);
    }
}
