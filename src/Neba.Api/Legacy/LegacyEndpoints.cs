using Neba.Api.Legacy.BowlerMemberships;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.HallOfFame;
using Neba.Api.Legacy.Registrations;
using Neba.Api.Legacy.Seasons.Complete;
using Neba.Api.Legacy.Tournaments;
using Neba.Api.Legacy.Tournaments.Complete;
using Neba.Api.Legacy.Tournaments.Stats;

namespace Neba.Api.Legacy;

internal static class LegacyEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapLegacyEndpoints()
        {
            app.MapNewBowler();
            app.MapUpdateBowler();

            app.MapNewBowlerMembership();
            app.MapUpdateBowlerMembership();
            app.MapDeleteBowlerMembership();

            app.MapNewRegistration();
            app.MapUpdateRegistration();
            app.MapDeleteRegistration();

            app.MapNewTournament();
            app.MapSyncSquadScores();
            app.MapCompleteTournament();
            app.MapSyncTournamentResults();
            app.MapSyncPaidEntryCount(); // TEMPORARY: remove when registrations move to the website
            app.MapUpdateTournamentStats();

            app.MapCompleteSeason();

            app.MapNewHallOfFameInduction();

            app.MapPing();
        }
    }
}