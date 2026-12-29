using ErrorOr;

namespace Neba.Api.Features.Tournaments;

// Maps a failed artifact command or query onto 404, 409 or 422. Takes the endpoint's own senders, which are only
// reachable from inside it.
internal static class TournamentArtifactResultSender
{
    public static async Task SendAsync(
        IReadOnlyCollection<Error> errors,
        Action<string> addError,
        Func<int, CancellationToken, Task> sendErrorsAsync,
        Func<CancellationToken, Task> sendNotFoundAsync,
        CancellationToken ct)
    {
        var first = errors.First();

        if (first.Type == ErrorType.NotFound)
        {
            await sendNotFoundAsync(ct);
            return;
        }

        foreach (var error in errors)
        {
            addError(error.Description);
        }

        await sendErrorsAsync(
            first.Type == ErrorType.Conflict
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status422UnprocessableEntity,
            ct);
    }
}
