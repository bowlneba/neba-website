using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Geography;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed class SaveBowlingCenterAddressCommandHandler(
    AppDbContext appDbContext,
    IAddressMatchProtector matchProtector,
    IFusionCache cache,
    ILogger<SaveBowlingCenterAddressCommandHandler> logger)
    : ICommandHandler<SaveBowlingCenterAddressCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        SaveBowlingCenterAddressCommand command, CancellationToken cancellationToken)
    {
        var certificationNumber = new CertificationNumber { Value = command.CertificationNumber };

        var center = await appDbContext.BowlingCenters
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .SingleOrDefaultAsync(candidate => candidate.CertificationNumber == certificationNumber, cancellationToken);

        if (center is null)
        {
            return BowlingCenterErrors.NotFound(command.CertificationNumber);
        }

        if (center.Version != command.Version)
        {
            return BowlingCenterErrors.AddressConcurrentChange;
        }

        var match = matchProtector.Unprotect(command.MatchToken);

        if (match.IsError)
        {
            return match.Errors;
        }

        var unit = string.IsNullOrWhiteSpace(command.Unit) ? null : command.Unit.Trim();
        var verified = center.VerifyAddress(match.Value with { Unit = unit });

        if (verified.IsError)
        {
            return verified.Errors;
        }

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogBowlingCenterAddressSaveConflict(exception, command.CertificationNumber);
            return BowlingCenterErrors.AddressConcurrentChange;
        }

        // The public center list, and the tournament and Series entries that embed a center, carry this tag.
        await cache.RemoveByTagAsync(CacheDescriptors.BowlingCenters.Tag, token: CancellationToken.None);

        return Result.Updated;
    }
}

internal static partial class SaveBowlingCenterAddressLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowling center {CertificationNumber} changed while its address was being saved.")]
    public static partial void LogBowlingCenterAddressSaveConflict(
        this ILogger<SaveBowlingCenterAddressCommandHandler> logger, Exception exception, string certificationNumber);
}