using System.Globalization;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Stats;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Tournaments.Stats;

// Regenerates the *entire season* a tournament belongs to, not just that tournament (see SeasonStatsRegenerator).
// Place/PrizeMoney/Points come from the website's own TournamentResult, already synced by
// SyncTournamentResultsJob, which this job is always chained after.
internal sealed class GenerateSeasonStatsJob(
    AppDbContext db,
    SeasonStatsRegenerator regenerator,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<GenerateSeasonStatsJob> logger)
{
    public async Task SyncAsync(int legacyTournamentId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        var tournament = await db.Set<Tournament>()
            .SingleOrDefaultAsync(t => t.LegacyId == legacyTournamentId, ct);
        if (tournament is null)
        {
            await NotifyUnlinkedTournamentAsync(legacyTournamentId, ct);
            return;
        }

        await regenerator.RegenerateAsync(tournament.SeasonId, ct);
    }

    private Task NotifyUnlinkedTournamentAsync(int legacyTournamentId, CancellationToken ct)
    {
        logger.LogLegacyTournamentNotSyncedForStatsGeneration(legacyTournamentId);

        var alert = new DiscordAlert(
            DiscordAlertSeverity.Critical,
            "Season stats generation could not be matched",
            "A legacy tournament was reported for season stats generation, but no website tournament is linked to it (no Tournament.LegacyId match). Stats were not generated. Re-fire the stats update after the tournament is linked.",
            new Dictionary<string, string>
            {
                ["LegacyTournamentId"] = legacyTournamentId.ToString(CultureInfo.InvariantCulture)
            });

        return manualInterventionNotifier.NotifyAsync(alert, ct);
    }
}
