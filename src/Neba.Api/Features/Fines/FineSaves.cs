using ErrorOr;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;

namespace Neba.Api.Features.Fines;

internal static partial class FineSaves
{
    extension(AppDbContext appDbContext)
    {
        /// <summary>Saves, turning a change made by someone else into <paramref name="concurrentChange"/>.</summary>
        public async Task<ErrorOr<Success>> SaveFineChangesAsync(
            Error concurrentChange, ILogger logger, CancellationToken cancellationToken)
        {
            try
            {
                await appDbContext.SaveChangesAsync(cancellationToken);
                return Result.Success;
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogFineChangedDuringSave(exception, concurrentChange.Code);
                return concurrentChange;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "A fine changed while it was being saved: {ErrorCode}.")]
    private static partial void LogFineChangedDuringSave(this ILogger logger, Exception exception, string errorCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "Fine not saved: the list already has a fine with this name.")]
    public static partial void LogFineTemplateNameTaken(this ILogger logger, Exception exception);
}
