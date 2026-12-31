using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class TournamentLineageErrors
{
    public static readonly Error Cancelled = Error.Conflict(
        code: "TournamentLineage.Cancelled",
        description: "A cancelled tournament has no lineage statement.");

    public static readonly Error NoRate = Error.Conflict(
        code: "TournamentLineage.NoRate",
        description: "Set the lineage rate first.");

    public static readonly Error SquadGamesUnknown = Error.Conflict(
        code: "TournamentLineage.SquadGamesUnknown",
        description: "The tournament has no number of games per squad.");

    public static readonly Error FinalsGamesUnknown = Error.Conflict(
        code: "TournamentLineage.FinalsGamesUnknown",
        description: "Enter the finals games first.");

    public static readonly Error ProjectedNotAccepted = Error.Conflict(
        code: "TournamentLineage.ProjectedNotAccepted",
        description: "The figures still include projected games.");

    public static readonly Error FinalsGamesNotTyped = Error.Conflict(
        code: "TournamentLineage.FinalsGamesNotTyped",
        description: "The finals games are worked out for this tournament.");

    public static readonly Error Busy = Error.Conflict(
        code: "TournamentLineage.Busy",
        description: "Someone else is saving this statement. Try again.");

    public static readonly Error RateOutOfRange = Error.Validation(
        code: "TournamentLineage.RateOutOfRange",
        description: "The rate must be above $0 and at most $99.99.");

    public static readonly Error DonationOutOfRange = Error.Validation(
        code: "TournamentLineage.DonationOutOfRange",
        description: "The donation must be from $0 to $9,999.99.");

    public static readonly Error FinalsGamesOutOfRange = Error.Validation(
        code: "TournamentLineage.FinalsGamesOutOfRange",
        description: "Finals games must be from 0 to 999.");
}
