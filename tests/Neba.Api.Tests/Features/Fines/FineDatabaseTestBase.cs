using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Fines;

/// <summary>Seeds the bowlers, tournaments and fines the fine handlers work on.</summary>
public abstract class FineDatabaseTestBase(AppDbContextFixture fixture) : IAsyncLifetime
{
    private protected AppDbContext DbContext { get; } = fixture.CreateDbContext();

    private readonly Season _season = SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2027, 12, 31));
    private protected FineTemplate Template { get; private set; } = null!;
    private int _nextLegacyId = 1;

    public virtual async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        Template = FineTemplateFactory.Create();
        await SaveAsync(_season, Template);
    }

    public virtual async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        await fixture.ResetAsync();
        await DbContext.DisposeAsync();
    }

    private protected AppDbContext NewContext(params Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor[] interceptors)
        => fixture.CreateDbContext(interceptors);

    private protected async Task SaveAsync(params object[] entities)
    {
        await using var context = fixture.CreateDbContext();
        context.AddRange(entities);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private protected async Task<Bowler> SeedBowlerAsync(string lastName, bool isDeceased = false)
    {
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Pat", lastName: lastName),
            legacyId: _nextLegacyId++,
            isDeceased: isDeceased);
        await SaveAsync(bowler);

        return bowler;
    }

    private protected async Task<Tournament> SeedTournamentAsync(DateOnly day, int squads = 1)
    {
        var tournament = TournamentFactory.Create(
            startDate: day,
            endDate: day,
            seasonId: _season.Id,
            squads:
            [
                .. Enumerable.Range(0, squads).Select(number => SquadFactory.Create(
                    bowlingDateTime: new DateTimeOffset(day.Year, day.Month, day.Day, 14 + number, 0, 0, TimeSpan.Zero)))
            ]);
        await SaveAsync(tournament);

        return tournament;
    }

    private protected async Task RegisterAsync(Bowler bowler, Squad squad, RegistrationStatus? status = null)
        => await SaveAsync(RegistrationFactory.Create(
            squad.Id, bowler.Id, status ?? RegistrationStatus.Paid, legacyId: _nextLegacyId++));

    /// <summary>A fine given at the tournament, which the caller may pay or waive before saving.</summary>
    private protected BowlerFine Fine(Bowler bowler, Tournament given, SquadId? squadId = null)
        => BowlerFineFactory.Create(bowler.Id, Template, givenTournamentId: given.Id, givenSquadId: squadId);
}
