using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Stats.Calculation;

// One shape for season stats data, whether it was read from the website or from the Software.
internal sealed record SeasonTournament(
    TournamentId Id, DateOnly StartDate, DateOnly EndDate, bool StatsEligible, TournamentType? Type);

internal sealed record QualifyingRow(BowlerId BowlerId, TournamentId TournamentId, int Score, int Games, int HighGame);

internal sealed record MatchPlayRow(
    BowlerId BowlerId, TournamentId TournamentId, int Score, int Games, int HighGame, bool Winner);

internal sealed record ResultRow(
    BowlerId BowlerId, TournamentId TournamentId, int Place, decimal PrizeMoney, int Points);

internal sealed record BowlerFacts(BowlerId BowlerId, bool IsWoman, DateOnly? DateOfBirth);

internal sealed record MembershipRow(BowlerId BowlerId, MembershipType Type, DateOnly EndDate);

internal sealed record CreditRow(BowlerId BowlerId, decimal Amount);

internal sealed record CupResultRow(BowlerId BowlerId, decimal Payout, DateOnly CupEnd);

// Side cash that no result holds, SMART included.
internal sealed record SideCashRow(BowlerId BowlerId, TournamentId TournamentId, decimal Amount);

internal sealed record SeasonStatsInput(
    IReadOnlyCollection<SeasonTournament> Tournaments,
    IReadOnlyCollection<QualifyingRow> Qualifying,
    IReadOnlyCollection<MatchPlayRow> MatchPlay,
    IReadOnlyCollection<ResultRow> Results,
    IReadOnlyCollection<BowlerFacts> Bowlers,
    IReadOnlyCollection<MembershipRow> Memberships,
    IReadOnlyCollection<CreditRow> Credits,
    IReadOnlyCollection<CupResultRow> CupResults,
    IReadOnlyCollection<SideCashRow> SideCash);