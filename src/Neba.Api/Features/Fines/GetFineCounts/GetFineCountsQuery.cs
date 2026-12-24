using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.GetFineCounts;

internal sealed record GetFineCountsQuery
    : IQuery<FineCountsDto>;
