using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;
using Neba.ServiceDefaults.Time;

namespace Neba.Api.Features.Series.ListStageSquads;

internal sealed class ListStageSquadsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListStageSquadsQuery, ErrorOr<IReadOnlyList<StageSquadSummaryDto>>>
{
    public async Task<ErrorOr<IReadOnlyList<StageSquadSummaryDto>>> HandleAsync(
        ListStageSquadsQuery query, CancellationToken cancellationToken)
    {
        var squads = await StageSquadsReader.ReadForStageAsync(appDbContext, query.SeriesId, query.StageId, cancellationToken);

        if (squads is null)
        {
            return SeriesAdvancementErrors.StageNotFound(query.StageId);
        }

        // The reader returns the Stage's squads; the squad the Stage uses is on the Stage's designation.
        var designation = await appDbContext.Series.AsNoTracking()
            .Where(series => series.Id == query.SeriesId)
            .SelectMany(series => series.Stages)
            .Where(stage => stage.Id == query.StageId)
            .Select(stage => new { SquadId = stage.SquadDesignation == null ? null : stage.SquadDesignation.SquadId })
            .SingleOrDefaultAsync(cancellationToken);

        // The Stage can go between the two reads.
        if (designation is null)
        {
            return SeriesAdvancementErrors.StageNotFound(query.StageId);
        }

        var selectedSquadId = designation.SquadId;

        return squads
            .Select(squad =>
            {
                var (date, time) = NebaTime.DateAndTimeOf(squad.BowlingDateTimeUtc);

                return new StageSquadSummaryDto(squad.SquadId, date, time, squad.HasScores, squad.SquadId == selectedSquadId);
            })
            .ToList();
    }
}