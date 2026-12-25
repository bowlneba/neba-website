using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.UndoFinePayment;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Tests.Features.Series;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.UndoFinePayment;

[IntegrationTest]
[Component("Fines")]
public sealed class UndoFinePaymentCommandHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    private static readonly DateOnly Day = new(2027, 1, 9);

    private async Task<BowlerFine> SeedAsync(TournamentStatus? paidAtStatus = null)
    {
        var bowler = await SeedBowlerAsync("Adams");
        var tournament = await SeedTournamentAsync(Day);
        var fine = BowlerFineFactory.CreatePaid(Fine(bowler, tournament), Day, tournament.Id);
        await SaveAsync(fine);

        if (paidAtStatus is not null)
        {
            await using var context = NewContext();
            await context.Tournaments
                .Where(t => t.Id == tournament.Id)
                .ExecuteUpdateAsync(
                    update => update.SetProperty(t => t.Status, paidAtStatus), TestContext.Current.CancellationToken);
        }

        return fine;
    }

    private static UndoFinePaymentCommand Command(BowlerFine fine, uint? version = null)
        => new()
        {
            FineId = fine.Id,
            Version = version ?? fine.Version
        };

    private Task<ErrorOr<Updated>> HandleAsync(UndoFinePaymentCommand command, AppDbContext? context = null)
        => new UndoFinePaymentCommandHandler(context ?? DbContext, NullLogger<UndoFinePaymentCommandHandler>.Instance)
            .HandleAsync(command, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "HandleAsync should save the change")]
    public async Task HandleAsync_ShouldSave()
    {
        // Arrange
        var fine = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(fine));

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await DbContext.BowlerFines.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
        saved.Status.ShouldBe(FineStatus.Unpaid);
        saved.PaidOn.ShouldBeNull();
        saved.PaidTournamentId.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should say a fine that does not exist is not found")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();

        // Act
        var result = await HandleAsync(Command(fine, version: 1));

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync should refuse a version that is out of date")]
    public async Task HandleAsync_ShouldRefuse_WhenVersionIsStale()
    {
        // Arrange
        var fine = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(fine, version: fine.Version + 1));

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.ConcurrentChange);
    }

    [Fact(DisplayName = "HandleAsync should refuse when someone else saves between the read and the write")]
    public async Task HandleAsync_ShouldRefuse_WhenChangedDuringSave()
    {
        // Arrange
        var fine = await SeedAsync();
        await using var context = NewContext(new BeforeSaveInterceptor(async ct =>
        {
            await using var other = NewContext();
            await other.Database.ExecuteSqlRawAsync("UPDATE app.bowler_fines SET amount = 99", ct);
        }));

        // Act
        var result = await HandleAsync(Command(fine), context);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.ConcurrentChange);
    }

    [Fact(DisplayName = "HandleAsync should refuse once the tournament it was paid at is complete")]
    public async Task HandleAsync_ShouldRefuse_WhenPaidTournamentIsComplete()
    {
        // Arrange
        var fine = await SeedAsync(TournamentStatus.Completed);

        // Act
        var result = await HandleAsync(Command(fine));

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.TournamentComplete);
    }
}