using ErrorOr;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a filing action was refused.</summary>
internal static class TaxFilingErrors
{
    private const string Prefix = "TaxReporting.TaxFiling.";

    public static readonly Error NotAuthorized = Error.Forbidden(
        Prefix + "NotAuthorized", "A filing needs the person and their two-factor proof.");

    public static readonly Error NoReturns = Error.Conflict(Prefix + "NoReturns", "There are no returns to act on.");

    public static readonly Error NotQueued = Error.Conflict(Prefix + "NotQueued", "This filing has already started.");

    public static readonly Error AlreadyFinished = Error.Conflict(Prefix + "AlreadyFinished", "This filing has finished.");

    public static Error NotFound(TaxFilingId id)
        => Error.NotFound(
            Prefix + "NotFound",
            "The filing was not found.",
            new Dictionary<string, object> { ["TaxFilingId"] = id.ToString() });
}
