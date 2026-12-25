using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Database;
using Neba.Api.Features.Fines.DeleteFine;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Tests.Features.Series;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.DeleteFine;

[IntegrationTest]
[Component("Fines")]
public sealed class DeleteFineCommandHandlerTests(AppDbContextFixture fixture)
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

    private static DeleteFineCommand Command(BowlerFine fine, uint? version = null)
        => new()
        {
            FineId = fine.Id,
            Version = version ?? fine.Version
        };

    private Task<ErrorOr<Deleted>> HandleAsync(DeleteFineCommand command, AppDbContext? context = null)
        => new DeleteFineCommandHandler(context ?? DbContext, NullLogger<DeleteFineCommandHandler>.Instance)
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
        (await DbContext.BowlerFines.AnyAsync(TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should count a fine already gone as deleted")]
    public async Task HandleAsync_ShouldSucceed_WhenAlreadyGone()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();

        // Act
        var result = await HandleAsync(Command(fine, version: 1));

        // Assert
        result.IsError.ShouldBeFalse();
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

    [Fact(DisplayName = "HandleAsync should refuse to delete a waived fine")]
    public async Task HandleAsync_ShouldRefuse_WhenWaived()
    {
        // Arrange
        var bowler = await SeedBowlerAsync("Adams");
        var tournament = await SeedTournamentAsync(new DateOnly(2027, 1, 9));
        var fine = BowlerFineFactory.CreateWaived(Fine(bowler, tournament));
        await SaveAsync(fine);

        // Act
        var result = await HandleAsync(Command(fine));

        // Assert
        result.FirstError.Code.ShouldBe("BowlerFine.NotUnpaid");
    }
}