using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Geography;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

internal sealed class SaveBowlerAddressCommandHandler(
    AppDbContext appDbContext,
    IAddressMatchProtector matchProtector,
    ISoftwareAddressWriteBack writeBack,
    TimeProvider timeProvider,
    ILogger<SaveBowlerAddressCommandHandler> logger)
    : ICommandHandler<SaveBowlerAddressCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(SaveBowlerAddressCommand command, CancellationToken cancellationToken)
    {
        var bowler = await appDbContext.Bowlers
            .SingleOrDefaultAsync(candidate => candidate.Id == command.BowlerId, cancellationToken);

        if (bowler is null || bowler.IsDeceased)
        {
            return BowlerErrors.NotFound(command.BowlerId);
        }

        if (bowler.Version != command.Version)
        {
            return BowlerErrors.AddressConcurrentChange;
        }

        var applied = command.Typed is { } typed
            ? KeepTyped(bowler, typed, command)
            : SaveMatch(bowler, command);

        if (applied.IsError)
        {
            return applied.Errors;
        }

        var saved = await BowlerAddressSaving.SaveOrConflictAsync(appDbContext, bowler.Id, logger, cancellationToken);

        return saved.IsError ? saved.Errors : Result.Updated;
    }

    private ErrorOr<Success> SaveMatch(Bowler bowler, SaveBowlerAddressCommand command)
    {
        var match = matchProtector.Unprotect(command.MatchToken ?? string.Empty);

        if (match.IsError)
        {
            return match.Errors;
        }

        var unit = string.IsNullOrWhiteSpace(command.Unit) ? null : command.Unit.Trim();

        return bowler.VerifyAddress(match.Value with { Unit = unit }, writeBack.IsEnabled, timeProvider.GetUtcNow());
    }

    private static ErrorOr<Success> KeepTyped(Bowler bowler, TypedBowlerAddress typed, SaveBowlerAddressCommand command)
    {
        var address = Address.CreateInRegion(
            typed.Street, command.Unit, typed.City, typed.Country, typed.Region, typed.PostalCode);

        return address.IsError
            ? address.Errors
            : bowler.KeepTypedAddress(address.Value, command.CannotBeVerified);
    }
}
