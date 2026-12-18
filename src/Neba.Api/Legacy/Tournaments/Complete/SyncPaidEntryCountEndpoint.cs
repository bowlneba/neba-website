using FluentValidation;

using Hangfire;

using Microsoft.AspNetCore.Mvc;

namespace Neba.Api.Legacy.Tournaments.Complete;

// TEMPORARY: remove when registrations move to the website.
// Re-runs only SyncPaidEntryCountJob for a Baker. Covers Bakers completed before deploy and Truncated Bakers
// (set from the admin panel, so the Software never fires). Safe to repeat: it overwrites the stored count.
// Reuses CompleteTournamentRequest, since the payload is the same legacy tournament id.
internal static class SyncPaidEntryCountEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapSyncPaidEntryCount()
        {
            app.MapPost("/tournaments/entry-count/sync", (
                CompleteTournamentRequest request,
                [FromServices] IValidator<CompleteTournamentRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                jobs.Enqueue<SyncPaidEntryCountJob>(job => job.SyncAsync(request.TournamentId, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}