using ErrorOr;

using Neba.Api.Features.Tournaments.LineageReports;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.MakeLineageOfficial;

internal sealed class MakeLineageOfficialCommandHandler(LineageWriter writer)
    : ICommandHandler<MakeLineageOfficialCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        MakeLineageOfficialCommand command, CancellationToken cancellationToken)
    {
        var made = await writer.MakeAsync(
            command.TournamentId, command.IncludeSquads, command.AcceptsProjected, cancellationToken);

        return made.IsError ? made.Errors : Result.Updated;
    }
}
