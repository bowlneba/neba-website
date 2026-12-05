using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed record ResetTwoFactorCommand
    : ICommand<Deleted>
{
    public required Ulid UserId { get; init; }

    public required Ulid CallerUserId { get; init; }
}