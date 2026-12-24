using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed class StreamTournamentChangesSummary
    : Summary<StreamTournamentChangesEndpoint>
{
    public StreamTournamentChangesSummary()
    {
        Summary = "Streams a message each time something about a tournament changes.";
        Description = "A server-sent event stream. It sends listening first, then changed each time something about the "
            + "tournament changes, and heartbeat when nothing has for a while. A message says that something changed, "
            + "never what: read the data after listening, and again after each changed. The stream ends itself after "
            + "a few minutes, so open another.";

        ExampleRequest = new StreamTournamentChangesRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<TournamentChangedEvent>(200, "The stream of change messages.",
            contentType: MediaTypeNames.Text.EventStream,
            example: new TournamentChangedEvent { Kind = TournamentChangeKinds.Lanes });

        Response(400, "The tournament ID is not a 26-character ULID.");
        Response(404, "The tournament was not found.");
        Response(429, "Too many requests from this address.");
        Response(503, "Too many live connections. Try again shortly.");
    }
}
