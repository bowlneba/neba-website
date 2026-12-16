using ErrorOr;

namespace Neba.Api.Features.TaxReporting;

// Maps a failed filing command onto 403, 404, 409 or 422. Takes the endpoint's own senders.
internal static class TaxFilingResultSender
{
    public static Task SendAsync(
        IReadOnlyCollection<Error> errors,
        Action<string> addError,
        Func<int, CancellationToken, Task> sendErrorsAsync,
        Func<CancellationToken, Task> sendNotFoundAsync,
        CancellationToken ct)
    {
        var first = errors.First();

        if (first.Type == ErrorType.NotFound)
        {
            return sendNotFoundAsync(ct);
        }

        foreach (var error in errors)
        {
            addError(error.Description);
        }

        var status = first.Type switch
        {
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status422UnprocessableEntity,
        };

        return sendErrorsAsync(status, ct);
    }
}
