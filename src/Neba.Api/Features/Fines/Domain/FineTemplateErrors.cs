using ErrorOr;

namespace Neba.Api.Features.Fines.Domain;

internal static class FineTemplateErrors
{
    public static Error NameRequired
        => Error.Validation(
            "FineTemplate.Name.Required",
            "Name is required.");

    public static Error DescriptionRequired
        => Error.Validation(
            "FineTemplate.Description.Required",
            "Description is required.");

    public static Error DefaultAmountInvalid
        => Error.Validation(
            "FineTemplate.DefaultAmount.Invalid",
            "The default amount must be above $0, in whole cents, and at most $9,999.99.");

    public static Error NotFound(FineTemplateId id)
        => Error.NotFound(
            "FineTemplate.NotFound",
            "The fine was not found.",
            new Dictionary<string, object> { { "FineTemplateId", id.ToString() } });

    public static Error NameTaken
        => Error.Conflict(
            "FineTemplate.Name.Taken",
            "The list already has a fine with this name.");

    public static Error HasBeenGiven
        => Error.Conflict(
            "FineTemplate.HasBeenGiven",
            "This fine has been given, so it cannot be deleted. Retire it instead.");

    public static Error ConcurrentChange
        => Error.Conflict(
            "FineTemplate.ConcurrentChange",
            "Someone else changed this fine. Reload it and try again.");
}
