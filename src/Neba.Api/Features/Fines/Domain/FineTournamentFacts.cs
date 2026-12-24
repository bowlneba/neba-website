using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Fines.Domain;

/// <summary>What a fine needs to know about a tournament. The handler reads it; the fine applies the rules.</summary>
internal sealed record FineTournamentFacts
{
    public required TournamentId Id { get; init; }
    public required TournamentStatus Status { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public required IReadOnlyCollection<SquadId> SquadIds { get; init; }

    /// <summary>Takes new fines once started, unless cancelled.</summary>
    public ErrorOr<Success> EnsureTakesFines(DateOnly today)
        => Status switch
        {
            _ when Status == TournamentStatus.Cancelled => BowlerFineErrors.TournamentCancelled,
            _ when today < StartDate => BowlerFineErrors.TournamentNotStarted,
            _ => Result.Success,
        };

    /// <summary>As <see cref="EnsureTakesFines"/>, and not once complete: its income is settled.</summary>
    public ErrorOr<Success> EnsureTakesPayments(DateOnly today)
        => Status == TournamentStatus.Completed ? BowlerFineErrors.TournamentComplete : EnsureTakesFines(today);

    public ErrorOr<Success> EnsureHasSquad(SquadId? squadId)
        => squadId is { } id && !SquadIds.Contains(id) ? BowlerFineErrors.SquadNotInTournament : Result.Success;
}
