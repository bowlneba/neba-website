using ErrorOr;

namespace Neba.Api.Features.Bowlers.Domain;

internal static class BowlerErrors
{
    public static Error NotFound(BowlerId bowlerId)
        => Error.NotFound(
            code: "Bowler.NotFound",
            description: "The specified bowler was not found.",
            metadata: new Dictionary<string, object>()
            {
                { "BowlerId", bowlerId.ToString() }
            });

    public static readonly Error AddressConcurrentChange =
        Error.Conflict(
            code: "Bowler.Address.ConcurrentChange",
            description: "The bowler changed since it was opened. Reload and try again.");

    public static readonly Error AddressSendNotRetryable =
        Error.Conflict(
            code: "Bowler.Address.SendNotRetryable",
            description: "This address cannot be sent to the software again right now.");

    public static readonly Error AddressCoordinatesRequired =
        Error.Validation(
            code: "Bowler.Address.CoordinatesRequired",
            description: "A verified address needs coordinates.");

    public static readonly Error CannotBeVerifiedHasCoordinates =
        Error.Validation(
            code: "Bowler.Address.CannotBeVerifiedHasCoordinates",
            description: "A verified address cannot be marked as one that cannot be verified.");
}
