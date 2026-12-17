using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.SetScholarships;

internal sealed record SetScholarshipsCommand : ICommand<Updated>
{
    public required int Year { get; init; }

    public required BowlerId BowlerId { get; init; }

    public required IReadOnlyCollection<ScholarshipMark> Marks { get; init; }
}

internal sealed record ScholarshipMark(TournamentId TournamentId, bool IsScholarship);
