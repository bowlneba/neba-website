using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.WaiveFine;
using Neba.Api.Tests.Features.Series;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.WaiveFine;

[IntegrationTest]
[Component("Fines")]
public sealed class WaiveFineCommandHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    private async Task<BowlerFine> SeedAsync()
    {
        var bowler = await SeedBowlerAsync("Adams");
        var tournament = await SeedTournamentAsync(new DateOnly(2027, 1, 9));
        var fine = Fine(bowler, tournament);
        await SaveAsync(fine);

        return fine;
    }

    private static WaiveFineCommand Command(BowlerFine fine, uint? version = null)
        => new()
        {
            FineId = fine.Id,
            Version = version ?? fine.Version,
            Reason = BowlerFineFactory.ValidWaiveReason
        };

    private Task<ErrorOr<Updated>> HandleAsync(WaiveFineCommand command, AppDbContext? context = null)
        => new WaiveFineCommandHandler(context ?? DbContext, NullLogger<WaiveFineCommandHandler>.Instance)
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
        saved.Status.ShouldBe(FineStatus.Waived);
        saved.WaiveReason.ShouldBe(BowlerFineFactory.ValidWaiveReason);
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
}