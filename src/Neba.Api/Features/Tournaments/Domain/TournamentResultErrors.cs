using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class TournamentResultErrors
{
    public static Error InvalidPlace(int place)
        => Error.Validation(
            code: "TournamentResult.Place.Invalid",
            description: "Place must be greater than zero.",
            metadata: new Dictionary<string, object> { { "Place", place } });

    public static Error InvalidPrizeMoney(decimal prizeMoney)
        => Error.Validation(
            code: "TournamentResult.PrizeMoney.Invalid",
            description: "Prize money must not be negative.",
            metadata: new Dictionary<string, object> { { "PrizeMoney", prizeMoney } });

    public static readonly Error NotFound = Error.NotFound(
        code: "TournamentResult.NotFound",
        description: "The bowler has no result in this tournament.");

    public static readonly Error NoPrizeMoney = Error.Conflict(
        code: "TournamentResult.Scholarship.NoPrizeMoney",
        description: "This result paid no prize money.");

    public static readonly Error ScholarshipNotAllowed = Error.Conflict(
        code: "TournamentResult.Scholarship.NotAllowed",
        description: "Only a bowler under 18 on January 1 of the tax year, with a birth date on file, can take scholarship money.");

    public static Error InvalidPoints(int points)
        => Error.Validation(
            code: "TournamentResult.Points.Invalid",
            description: "Points must not be negative.",
            metadata: new Dictionary<string, object> { { "Points", points } });
}