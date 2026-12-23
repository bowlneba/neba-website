using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetOilPatternRecordQuery, ErrorOr<OilPatternRecordDto>>
{
    public async Task<ErrorOr<OilPatternRecordDto>> HandleAsync(
        GetOilPatternRecordQuery query, CancellationToken cancellationToken)
    {
        var row = await appDbContext.OilPatterns
            .AsNoTracking()
            .Where(pattern => pattern.Id == query.OilPatternId)
            .Select(pattern => new
            {
                pattern.Id,
                pattern.Name,
                pattern.Length,
                pattern.Volume,
                pattern.LeftRatio,
                pattern.RightRatio,
                pattern.KegelId,
                pattern.Version,
                Tournaments = pattern.Tournaments
                    .OrderByDescending(link => link.Tournament.StartDate)
                    .ThenBy(link => link.Tournament.Id)
                    .Select(link => new OilPatternTournamentDto
                    {
                        Id = link.Tournament.Id,
                        Name = link.Tournament.Name,
                        Season = link.Tournament.Season.Description,
                        StartDate = link.Tournament.StartDate,
                        EndDate = link.Tournament.EndDate
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? OilPatternErrors.NotFound(query.OilPatternId)
            : new OilPatternRecordDto
            {
                Id = row.Id,
                Name = row.Name,
                Length = row.Length,
                Volume = row.Volume,
                LeftRatio = row.LeftRatio,
                RightRatio = row.RightRatio,
                KegelId = row.KegelId,
                LengthCategory = PatternLengthCategory.FromLength(row.Length).Name,
                RatioCategory = PatternRatioCategory.FromRatios(row.LeftRatio, row.RightRatio).Name,
                Version = row.Version,
                Tournaments = row.Tournaments
            };
    }
}