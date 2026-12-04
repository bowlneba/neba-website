using ErrorOr;

using FluentValidation.Results;

namespace Neba.Api.Security.TwoFactor;

/// <summary>
/// Maps a failed two-factor command onto HTTP: 401 for a bad challenge or missing user, 409 for state, and 422
/// naming the field that was wrong.
/// </summary>
internal static class TwoFactorResultSender
{
    public static async Task SendAsync(
        Error error,
        Action<ValidationFailure> addError,
        Func<int, CancellationToken, Task> sendErrorsAsync,
        Func<CancellationToken, Task> sendUnauthorizedAsync,
        CancellationToken ct)
    {
        if (error.Type is ErrorType.Unauthorized or ErrorType.NotFound)
        {
            await sendUnauthorizedAsync(ct);
            return;
        }

        if (error.Type == ErrorType.Conflict)
        {
            addError(new ValidationFailure("generalErrors", error.Description) { ErrorCode = error.Code });
            await sendErrorsAsync(StatusCodes.Status409Conflict, ct);
            return;
        }

        var field = error.Code == TwoFactorErrors.IncorrectPassword.Code ? "password" : "code";
        addError(new ValidationFailure(field, error.Description) { ErrorCode = error.Code });
        await sendErrorsAsync(StatusCodes.Status422UnprocessableEntity, ct);
    }
}