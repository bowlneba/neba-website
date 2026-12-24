using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListFineTemplates;

internal sealed record ListFineTemplatesQuery
    : IQuery<IReadOnlyCollection<FineTemplateDto>>;
