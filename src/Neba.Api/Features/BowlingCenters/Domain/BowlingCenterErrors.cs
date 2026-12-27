using ErrorOr;

namespace Neba.Api.Features.BowlingCenters.Domain;

internal static class BowlingCenterErrors
{
    public static Error NotFound(string certificationNumber)
        => Error.NotFound(
            code: "BowlingCenter.NotFound",
            description: "The specified bowling center was not found.",
            metadata: new Dictionary<string, object>
            {
                { "CertificationNumber", certificationNumber }
            });

    public static readonly Error AddressConcurrentChange =
        Error.Conflict(
            code: "BowlingCenter.Address.ConcurrentChange",
            description: "The bowling center changed since it was opened. Reload and try again.");

    public static readonly Error LanesConcurrentChange =
        Error.Conflict(
            code: "BowlingCenter.Lanes.ConcurrentChange",
            description: "The bowling center changed since it was opened. Reload and try again.");

    public static readonly Error AddressCoordinatesRequired =
        Error.Validation(
            code: "BowlingCenter.Address.CoordinatesRequired",
            description: "A bowling center address needs coordinates.");

    public static readonly Error AddressMustBeInUnitedStates =
        Error.Validation(
            code: "BowlingCenter.Address.MustBeInUnitedStates",
            description: "A bowling center address must be in the United States.");
}