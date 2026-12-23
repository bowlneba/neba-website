using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class OilPatternErrors
{
    public static Error NameRequired
        => Error.Validation("OilPattern.Name.Required", "Name must not be empty.");

    public static Error LengthMustBePositive
        => Error.Validation("OilPattern.Length.MustBePositive", "Length must be greater than zero.");

    public static Error VolumeMustBePositive
        => Error.Validation("OilPattern.Volume.MustBePositive", "Volume must be greater than zero.");

    public static Error LeftRatioInvalid
        => Error.Validation("OilPattern.LeftRatio.Invalid", "Left ratio must not be negative.");

    public static Error RightRatioInvalid
        => Error.Validation("OilPattern.RightRatio.Invalid", "Right ratio must not be negative.");

    public static Error LengthTooLong
        => Error.Validation("OilPattern.Length.TooLong", "Length must be 60 feet or less.");

    public static Error VolumeTooLarge
        => Error.Validation("OilPattern.Volume.TooLarge", "Volume must be below 100 mL.");

    public static Error LeftRatioTooLarge
        => Error.Validation("OilPattern.LeftRatio.TooLarge", "Left ratio must be below 100.");

    public static Error RightRatioTooLarge
        => Error.Validation("OilPattern.RightRatio.TooLarge", "Right ratio must be below 100.");

    public static Error KegelIdNotFound
        => Error.Validation("OilPattern.KegelId.NotFound", "Kegel has no pattern with this ID.");

    public static Error KegelIdNotAPattern
        => Error.Validation("OilPattern.KegelId.NotAPattern", "This Kegel ID does not open a pattern.");

    public static Error NotFound(OilPatternId id)
        => Error.NotFound(
            code: "OilPattern.NotFound",
            description: "The oil pattern was not found.",
            metadata: new Dictionary<string, object> { { "OilPatternId", id.Value.ToString() } });

    public static Error ConcurrentChange
        => Error.Conflict("OilPattern.ConcurrentChange", "Someone else changed this pattern. Reload it and try again.");

    public static Error InUse(IReadOnlyCollection<string> tournamentNames)
        => Error.Conflict(
            code: "OilPattern.InUse",
            description: $"This pattern cannot be deleted. It is used by: {string.Join("; ", tournamentNames)}.",
            metadata: new Dictionary<string, object> { { "Tournaments", tournamentNames } });

    public static Error KegelIdAlreadyExists(Guid kegelId)
        => Error.Conflict(
            code: "OilPattern.KegelId.AlreadyExists",
            description: "A pattern with this Kegel ID already exists.",
            metadata: new Dictionary<string, object> { { "KegelId", kegelId } });
}