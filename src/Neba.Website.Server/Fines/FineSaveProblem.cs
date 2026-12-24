using ErrorOr;

using Neba.Website.Server.Services;

namespace Neba.Website.Server.Fines;

/// <summary>What a dialog says after a failed save, and what the person can do next.</summary>
/// <param name="Message">Why it failed.</param>
/// <param name="CanReload">The page may be out of date, so the dialog offers Reload.</param>
/// <param name="CanSaveAgain">False when a second save could repeat the first.</param>
public sealed record FineSaveProblem(string Message, bool CanReload, bool CanSaveAgain)
{
    internal static FineSaveProblem From(Error error)
        => error.Type switch
        {
            ErrorType.Validation => new(error.Description, CanReload: false, CanSaveAgain: true),

            // A 409 means something changed after the page loaded, and the API's text says what. A name that is already in
            // the loaded list never gets this far: FineTemplateModal refuses it first.
            ErrorType.Conflict => new(error.Description, CanReload: true, CanSaveAgain: true),
            ErrorType.NotFound => new("This is no longer there. Reload to see what changed.", CanReload: true, CanSaveAgain: false),
            _ when error.IsPermissionRefusal => new("You do not have permission to do this.", CanReload: false, CanSaveAgain: true),
            _ when error.IsTooManyRequests => new(error.Description, CanReload: false, CanSaveAgain: true),

            // No answer. The same fine can be given twice, so a second try could charge the bowler twice.
            _ => new("This may or may not have been saved. Reload and check the list.", CanReload: true, CanSaveAgain: false),
        };
}
