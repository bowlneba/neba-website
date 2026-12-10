using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class SkippedTournamentResultErrors
{
    public static Error LegacyBowlerIdInvalid(int legacyBowlerId)
        => Error.Validation(
            code: "SkippedTournamentResult.LegacyBowlerId.Invalid",
            description: "The Software bowler id must be greater than zero.",
            metadata: new Dictionary<string, object> { { "LegacyBowlerId", legacyBowlerId } });

    public static Error RowCountInvalid(int rowCount)
        => Error.Validation(
            code: "SkippedTournamentResult.RowCount.Invalid",
            description: "Row count must be greater than zero.",
            metadata: new Dictionary<string, object> { { "RowCount", rowCount } });

    public static readonly Error SoftwarePrizeMoneyInvalid = Error.Validation(
        code: "SkippedTournamentResult.SoftwarePrizeMoney.Invalid",
        description: $"Software prize money must be between 0 and {SkippedTournamentResult.MaxSoftwarePrizeMoney}.");

    public static readonly Error ErrorCodeRequired = Error.Validation(
        code: "SkippedTournamentResult.ErrorCode.Required",
        description: "A rejected row needs the refusing error's code.");

    public static Error ErrorCodeTooLong(int length)
        => Error.Validation(
            code: "SkippedTournamentResult.ErrorCode.TooLong",
            description: $"Error code must be {SkippedTournamentResult.ErrorCodeMaxLength} characters or fewer.",
            metadata: new Dictionary<string, object> { { "Length", length } });

    public static Error ErrorCodeNotAllowed(SkippedResultReason reason)
        => Error.Validation(
            code: "SkippedTournamentResult.ErrorCode.NotAllowed",
            description: "Only a rejected row has an error code.",
            metadata: new Dictionary<string, object> { { "Reason", reason.Name } });
}
