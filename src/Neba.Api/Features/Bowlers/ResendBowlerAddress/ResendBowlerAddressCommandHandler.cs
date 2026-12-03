using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressCommandHandler(
    AppDbContext appDbContext,
    ISoftwareAddressWriteBack writeBack,
    TimeProvider timeProvider,
    ILogger<ResendBowlerAddressCommandHandler> logger)
    : ICommandHandler<ResendBowlerAddressCommand, Success>
{
    public async Task<ErrorOr<Success>> HandleAsync(ResendBowlerAddressCommand command, CancellationToken cancellationToken)
    {
        var bowler = await appDbContext.Bowlers
            .SingleOrDefaultAsync(candidate => candidate.Id == command.BowlerId, cancellationToken);

        if (bowler is null || bowler.IsDeceased)
        {
            return BowlerErrors.NotFound(command.BowlerId);
        }

        var queued = bowler.RetrySoftwareSend(writeBack.IsEnabled, timeProvider.GetUtcNow());

        return queued.IsError
            ? queued.Errors
            : await BowlerAddressSaving.SaveOrConflictAsync(appDbContext, bowler.Id, logger, cancellationToken);
    }
}
