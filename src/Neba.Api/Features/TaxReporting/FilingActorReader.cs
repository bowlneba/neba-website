using ErrorOr;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security.Infrastructure.Authorization;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Takes the two-factor time from the stored session, not the token. The endpoint policy judged its age.</summary>
internal sealed class FilingActorReader(IStoredSessionReader sessions)
{
    public async Task<ErrorOr<FilingActor>> ReadAsync(FilingCaller caller, CancellationToken ct)
    {
        if (caller.UserId is not { } userId)
        {
            return TaxFilingErrors.NotAuthorized;
        }

        var stored = await sessions.ReadAsync(userId, ct);

        return stored?.TwoFactorCodeAcceptedAt is { } acceptedAt
            ? new FilingActor(userId.ToString(), caller.Name, acceptedAt)
            : TaxFilingErrors.NotAuthorized;
    }
}
