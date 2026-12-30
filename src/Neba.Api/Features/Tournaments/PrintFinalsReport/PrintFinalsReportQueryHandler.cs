using ErrorOr;

using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.PrintFinalsReport;

internal sealed class PrintFinalsReportQueryHandler(FinalsReportBuilder builder)
    : IQueryHandler<PrintFinalsReportQuery, ErrorOr<FinalsReportFileDto>>
{
    public async Task<ErrorOr<FinalsReportFileDto>> HandleAsync(
        PrintFinalsReportQuery query, CancellationToken cancellationToken)
    {
        var subject = await builder.ReadAsync(query.TournamentId, cancellationToken);

        if (subject.IsError)
        {
            return subject.Errors;
        }

        var file = await builder.PrintAsync(
            subject.Value, query.Report, query.Round, query.IncludeUndetermined, cancellationToken);

        return file.IsError ? file.Errors : new FinalsReportFileDto(file.Value.Pdf, file.Value.FileName);
    }
}
