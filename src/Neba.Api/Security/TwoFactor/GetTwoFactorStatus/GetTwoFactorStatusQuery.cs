using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed record GetTwoFactorStatusQuery
    : IQuery<ErrorOr<TwoFactorStatusDto>>
{
    public required Ulid UserId { get; init; }
}