using Neba.Api.Security.Domain;

namespace Neba.Api.Security.Infrastructure.Authorization;

/// <summary>Reads the stored session record of a user, the one place a sign-out, turn-off or reset shows.</summary>
internal interface IStoredSessionReader
{
    /// <summary>The user's stored session record, or null when there is none or it cannot be read.</summary>
    Task<StoredRefreshToken?> ReadAsync(Ulid userId, CancellationToken cancellationToken);
}
