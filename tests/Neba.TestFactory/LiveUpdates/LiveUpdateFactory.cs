using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;

namespace Neba.TestFactory.LiveUpdates;

public static class LiveUpdateFactory
{
    public const string ValidTournamentId = "01JX0000000000000000000001";
    public const string ValidKind = TournamentChangeKinds.Lanes;

    internal static LiveUpdate Create(TournamentId? tournamentId = null, string? kind = null)
        => new(tournamentId ?? new TournamentId(ValidTournamentId), kind ?? ValidKind);
}
