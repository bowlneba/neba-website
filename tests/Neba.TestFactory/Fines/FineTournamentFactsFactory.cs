using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Fines;

internal static class FineTournamentFactsFactory
{
    public static readonly DateOnly ValidStartDate = new(2027, 1, 9);
    public static readonly DateOnly ValidEndDate = new(2027, 1, 10);

    public static FineTournamentFacts Create(
        TournamentId? id = null,
        TournamentStatus? status = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        IReadOnlyCollection<SquadId>? squadIds = null)
        => new()
        {
            Id = id ?? TournamentId.New(),
            Status = status ?? TournamentStatus.Scheduled,
            StartDate = startDate ?? ValidStartDate,
            EndDate = endDate ?? ValidEndDate,
            SquadIds = squadIds ?? [SquadId.New()]
        };
}
