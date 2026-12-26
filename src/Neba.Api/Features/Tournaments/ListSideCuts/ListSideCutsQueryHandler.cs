using System.Drawing;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListSideCuts;

internal sealed class ListSideCutsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListSideCutsQuery, SideCutsDto>
{
    public async Task<SideCutsDto> HandleAsync(ListSideCutsQuery query, CancellationToken cancellationToken)
    {
        var sideCuts = await appDbContext.SideCuts
            .AsNoTracking()
            .Include(sideCut => sideCut.CriteriaGroups).ThenInclude(group => group.Criteria)
            .Where(sideCut => sideCut.Active)
            .OrderBy(sideCut => sideCut.DisplayOrder)
            .ToListAsync(cancellationToken);

        return new SideCutsDto
        {
            SideCuts =
            [
                .. sideCuts.Select(sideCut => new SideCutDto
                {
                    Id = sideCut.Id,
                    Name = sideCut.Name,
                    Color = ColorTranslator.ToHtml(sideCut.Indicator),
                    DisplayOrder = sideCut.DisplayOrder
                })
            ],
            Profiles =
            [
                .. SideCutProfile.For(sideCuts).Select(profile => new SideCutProfileDto
                {
                    Gender = profile.Gender?.Name,
                    MinimumAge = profile.MinimumAge,
                    MaximumAge = profile.MaximumAge,
                    SideCutIds = profile.Fits
                })
            ]
        };
    }
}