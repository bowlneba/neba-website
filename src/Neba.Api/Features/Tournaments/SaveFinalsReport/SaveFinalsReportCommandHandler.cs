using ErrorOr;

using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SaveFinalsReport;

internal sealed class SaveFinalsReportCommandHandler(SavedReportWriter writer)
    : ICommandHandler<SaveFinalsReportCommand, SavedFinalsReportDto>
{
    // Saved while staff wait, so they see the result.
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<SavedFinalsReportDto>> HandleAsync(
        SaveFinalsReportCommand command, CancellationToken cancellationToken)
    {
        var saved = await writer.SaveAsync(command.TournamentId, command.Report, LockWait, cancellationToken);

        return saved.IsError
            ? saved.Errors
            : new SavedFinalsReportDto
            {
                ArtifactId = saved.Value.ArtifactId.ToString(),
                SavedAtUtc = saved.Value.SavedAtUtc,
                OutdatedAtUtc = saved.Value.OutdatedAtUtc
            };
    }
}
