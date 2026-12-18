using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.MarkTaxPayComplete;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.MarkTaxPayComplete;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class MarkTaxPayCompleteCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static MarkTaxPayCompleteCommandHandler Handler(AppDbContext db)
        => new(
            db, new TaxPayEntryCountReader(db), new TaxPayReader(db), new FakeTimeProvider(TaxPayHandlers.Now),
            NullLogger<MarkTaxPayCompleteCommandHandler>.Instance);

    private async Task<ErrorOr<CompletedTaxPayDto>> HandleAsync(MarkTaxPayCompleteCommand command, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await Handler(db).HandleAsync(command, ct);
    }

    private async Task<int> CountMarksAsync(CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await db.TaxPayYears.CountAsync(ct);
    }

    [Fact(DisplayName = "HandleAsync should mark an empty year with who and when")]
    public async Task HandleAsync_ShouldMarkEmptyYear()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await HandleAsync(MarkTaxPayCompleteCommandFactory.Create(), ct);

        // Assert
        result.Value.ShouldBe(new CompletedTaxPayDto(SetTaxPayAmountCommandFactory.ValidUserName, TaxPayHandlers.Now));
        (await CountMarksAsync(ct)).ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should return the existing mark unchanged when the year is already complete")]
    public async Task HandleAsync_ShouldReturnExistingMark()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using (var db = fixture.CreateDbContext())
        {
            db.TaxPayYears.Add(TaxPayYearFactory.Create(taxYear: 2026, completedByName: "first@example.com"));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var result = await HandleAsync(MarkTaxPayCompleteCommandFactory.Create(), ct);

        // Assert
        result.Value.ShouldBe(new CompletedTaxPayDto("first@example.com", TaxPayYearFactory.ValidCompletedAtUtc));
    }

    [Theory(DisplayName = "HandleAsync should need the warnings acknowledged when the count is not final or an amount is marked")]
    [InlineData("notFinal", false, true, TestDisplayName = "Not final, not acknowledged")]
    [InlineData("notFinal", true, false, TestDisplayName = "Not final, acknowledged")]
    [InlineData("marked", false, true, TestDisplayName = "Marked amount, not acknowledged")]
    [InlineData("marked", true, false, TestDisplayName = "Marked amount, acknowledged")]
    public async Task HandleAsync_ShouldWarn(string warning, bool acknowledged, bool refused)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        if (warning == "notFinal")
        {
            var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
            await TaxPaySeed.SeedTournamentAsync(
                fixture, season, new DateOnly(2026, 9, 1), ct, status: TournamentStatus.Scheduled);
        }
        else
        {
            // No tournaments, so the count is 0 and an amount saved at 40 is marked.
            var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, 1, ct);
            await using var db = fixture.CreateDbContext();
            db.TaxPayAmounts.Add(TaxPayAmountFactory.Create(bowlerId: bowlers[0], entryCountWhenSet: 40));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var result = await HandleAsync(
            MarkTaxPayCompleteCommandFactory.Create(acknowledgeWarnings: acknowledged), ct);

        // Assert
        result.IsError.ShouldBe(refused);
        (await CountMarksAsync(ct)).ShouldBe(refused ? 0 : 1);

        if (refused)
        {
            result.FirstError.Code.ShouldBe(TaxPayErrors.YearWarningsNotAcknowledged.Code);
        }
    }

    [Fact(DisplayName = "HandleAsync should return Conflict when two marks race")]
    public async Task HandleAsync_ShouldReturnConflict_WhenTwoMarksRace()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var interceptor = new ConflictInjectingInterceptor(async token =>
        {
            await using var other = fixture.CreateDbContext();
            other.TaxPayYears.Add(TaxPayYearFactory.Create(taxYear: 2026));
            await other.SaveChangesAsync(token);
        });
        await using var db = fixture.CreateDbContext(interceptor);

        // Act
        var result = await Handler(db).HandleAsync(MarkTaxPayCompleteCommandFactory.Create(), ct);

        // Assert
        interceptor.Injected.ShouldBe(1);
        result.FirstError.Code.ShouldBe(TaxPayErrors.YearConcurrentChange.Code);
        (await CountMarksAsync(ct)).ShouldBe(1);
    }
}
