using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListFineTemplates;

internal sealed class ListFineTemplatesQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListFineTemplatesQuery, IReadOnlyCollection<FineTemplateDto>>
{
    public async Task<IReadOnlyCollection<FineTemplateDto>> HandleAsync(
        ListFineTemplatesQuery query, CancellationToken cancellationToken)
        => await appDbContext.FineTemplates
            .AsNoTracking()
            .OrderBy(template => template.IsRetired)
            .ThenBy(template => template.Name)
            .Select(template => new FineTemplateDto
            {
                Id = template.Id,
                Name = template.Name,
                Description = template.Description,
                DefaultAmount = template.DefaultAmount,
                IsRetired = template.IsRetired,
                HasBeenGiven = appDbContext.BowlerFines.Any(fine => fine.FineTemplateId == template.Id),
                Version = template.Version,
            })
            .ToListAsync(cancellationToken);
}
