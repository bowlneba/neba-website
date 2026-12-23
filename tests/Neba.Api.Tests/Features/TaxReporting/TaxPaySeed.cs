using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

/// <summary>Seeds tournaments with squads and scores for the pay tests. Save the season first.</summary>
internal static class TaxPaySeed
{
    internal static async Task<IReadOnlyList<BowlerId>> SeedBowlersAsync(
        AppDbContextFixture fixture, int count, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(fixture);

        var bowlers = Enumerable.Range(0, count).Select(_ => BowlerFactory.Create()).ToList();

        await using var db = fixture.CreateDbContext();
        db.Bowlers.AddRange(bowlers);
        await db.SaveChangesAsync(ct);

        return bowlers.ConvertAll(bowler => bowler.Id);
    }

    internal static async Task<Season> SeedSeasonAsync(AppDbContextFixture fixture, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(fixture);

        var season = TaxReportingSeed.WideSeason();

        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        await db.SaveChangesAsync(ct);

        return season;
    }

    private static int _legacyCheckInId;

    /// <summary>One tournament; each item of <paramref name="squads"/> is a squad holding those bowlers.</summary>
    internal static async Task<Tournament> SeedTournamentAsync(
        AppDbContextFixture fixture,
        Season season,
        DateOnly endDate,
        CancellationToken ct,
        IReadOnlyList<IReadOnlyList<BowlerId>>? squads = null,
        TournamentType? type = null,
        TournamentStatus? status = null,
        int games = 1,
        bool resultsRecorded = true,
        int? paidEntryCount = null,
        DateOnly? startDate = null,
        string? name = null,
        RegistrationStatus? registrationStatus = null)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(season);

        var finalStatus = status ?? TournamentStatus.Completed;
        var finished = finalStatus == TournamentStatus.Completed || finalStatus == TournamentStatus.Truncated;
        var squadList = squads ?? [];

        var tournament = TournamentFactory.Create(
            name: name,
            tournamentType: type ?? TournamentType.Doubles,
            startDate: startDate ?? endDate,
            endDate: endDate,
            seasonId: season.Id,
            squads: [.. squadList.Select((_, index) => SquadFactory.Create(
                bowlingDateTime: new DateTimeOffset(endDate, new TimeOnly(14 + index, 0), TimeSpan.Zero)))],
            status: finalStatus,
            resultsRecordedAt: finished && resultsRecorded ? TournamentFactory.ValidPaidEntryCountCopiedAt : null,
            paidEntryCount: paidEntryCount);

        var created = tournament.Squads.OrderBy(squad => squad.BowlingDateTimeUtc).ToList();

        await using var db = fixture.CreateDbContext();
        db.Tournaments.Add(tournament);

        for (var i = 0; i < squadList.Count; i++)
        {
            foreach (var bowlerId in squadList[i])
            {
                for (var game = 1; game <= games; game++)
                {
                    db.SquadScores.Add(SquadScoreFactory.Create(created[i].Id, bowlerId, (short)game));
                }
            }
        }

        for (var i = 0; i < squadList.Count; i++)
        {
            foreach (var bowlerId in squadList[i])
            {
                db.Registrations.Add(RegistrationFactory.Create(
                    created[i].Id, bowlerId, status: registrationStatus, legacyId: Interlocked.Increment(ref _legacyCheckInId)));
            }
        }

        await db.SaveChangesAsync(ct);

        return tournament;
    }
}