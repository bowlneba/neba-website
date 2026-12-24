using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.RecordFinePayment;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Tests.Features.Series;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.RecordFinePayment;

[IntegrationTest]
[Component("Fines")]
public sealed class RecordFinePaymentCommandHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    private static readonly DateOnly Day = new(2027, 1, 9);
    private static readonly DateTimeOffset Now = new(2027, 2, 1, 17, 0, 0, TimeSpan.Zero);

    private async Task<BowlerFine> SeedAsync()
    {
        var bowler = await SeedBowlerAsync("Adams");
        var tournament = await SeedTournamentAsync(Day);
        var fine = Fine(bowler, tournament);
        await SaveAsync(fine);

        return fine;
    }

    private static RecordFinePaymentCommand Command(BowlerFine fine, uint? version = null)
        => new()
        {
            FineId = fine.Id,
            Version = version ?? fine.Version,
            PaidOn = Day
        };

    private Task<ErrorOr<Updated>> HandleAsync(RecordFinePaymentCommand command, AppDbContext? context = null)
        => new RecordFinePaymentCommandHandler(context ?? DbContext, new FakeTimeProvider(Now), NullLogger<RecordFinePaymentCommandHandler>.Instance)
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
        saved.Status.ShouldBe(FineStatus.Paid);
        saved.PaidOn.ShouldBe(Day);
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

    [Fact(DisplayName = "HandleAsync should record the tournament and squad it was paid at")]
    public async Task HandleAsync_ShouldSaveWhereItWasPaid()
    {
        // Arrange
        var fine = await SeedAsync();
        var later = await SeedTournamentAsync(new DateOnly(2027, 1, 23));
        var command = Command(fine) with
        {
            PaidOn = later.StartDate,
            TournamentId = later.Id,
            SquadId = later.Squads.Single().Id
        };

        // Act
        var result = await HandleAsync(command);

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await DbContext.BowlerFines.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
        saved.PaidTournamentId.ShouldBe(later.Id);
        saved.PaidSquadId.ShouldBe(command.SquadId);
    }

    [Fact(DisplayName = "HandleAsync should refuse a tournament that does not exist")]
    public async Task HandleAsync_ShouldRefuse_WhenPaidTournamentIsMissing()
    {
        // Arrange
        var fine = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(fine) with { TournamentId = TournamentId.New() });

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.PaidTournamentNotFound);
    }
}
