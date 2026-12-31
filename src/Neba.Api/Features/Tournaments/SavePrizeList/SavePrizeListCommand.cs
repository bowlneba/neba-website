using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SavePrizeList;

internal sealed record SavePrizeListCommand : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required IReadOnlyCollection<SidePrizeDefinition> SidePrizes { get; init; }
    public required decimal? HighSideCutTotal { get; init; }
    public required IReadOnlyCollection<PlaceScholarshipMark> PlaceMarks { get; init; }
}

internal sealed record PlaceScholarshipMark(BowlerId BowlerId, bool IsScholarship);
