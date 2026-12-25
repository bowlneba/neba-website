using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListSideCuts;

internal sealed record ListSideCutsQuery
    : IQuery<SideCutsDto>;
