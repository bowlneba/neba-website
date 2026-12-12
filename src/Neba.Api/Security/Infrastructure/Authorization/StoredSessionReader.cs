using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.Infrastructure.Authorization;

internal sealed class StoredSessionReader(SecurityDbContext dbContext, ILogger<StoredSessionReader> logger)
    : IStoredSessionReader
{
    public async Task<StoredRefreshToken?> ReadAsync(Ulid userId, CancellationToken cancellationToken)
    {
        var json = await dbContext.Set<IdentityUserToken<Ulid>>()
            .AsNoTracking()
            .Where(token => token.UserId == userId
                && token.LoginProvider == RefreshTokenStore.Provider
                && token.Name == RefreshTokenStore.Name)
            .Select(token => token.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (json is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<StoredRefreshToken>(json);
        }
        catch (JsonException ex)
        {
            logger.LogSessionRecordUnreadable(ex, userId);
            return null;
        }
    }
}

internal static partial class StoredSessionReaderLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to deserialize the stored session record for user {UserId}")]
    public static partial void LogSessionRecordUnreadable(
        this ILogger<StoredSessionReader> logger, Exception ex, Ulid userId);
}
