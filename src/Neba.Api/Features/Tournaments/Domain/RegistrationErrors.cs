using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class RegistrationErrors
{
    public static Error InvalidLegacyId
        => Error.Validation(
            code: "Registration.LegacyId.Invalid",
            description: "The check-in's identifier must be greater than zero.");

    public static Error InvalidLaneAssignment
        => Error.Validation(
            code: "Registration.LaneAssignment.Invalid",
            description: "A lane assignment needs a lane number from 1 to 99 and one or two letters.");
}
