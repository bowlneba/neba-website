using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;

internal sealed class RemoveTaxPayAmountCommandHandler(
    AppDbContext db, TaxPayEntryCountReader counts, TaxPayReader reader, TaxPayLock payLock,
    IBackgroundJobScheduler scheduler, TimeProvider clock, ILogger<RemoveTaxPayAmountCommandHandler> logger)
    : ICommandHandler<RemoveTaxPayAmountCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(RemoveTaxPayAmountCommand command, CancellationToken cancellationToken)
    {
        if (command.Caller.UserId is not { } userId) { return TaxPayErrors.NotAuthorized; }
        var actor = new FilingActor(userId.ToString(), command.Caller.Name, null);

        // Held to the end of the save, so no other pay write of the year runs between the reads and it.
        using var held = await payLock.AcquireAsync(command.Year, cancellationToken);
        if (held is null) { return TaxPayErrors.AmountConcurrentChange; }

        var existing = await db.TaxPayAmounts.SingleOrDefaultAsync(row => row.TaxYear == command.Year && row.BowlerId == command.BowlerId, cancellationToken);
        if (existing is null) { return Result.Deleted; }                      // already gone: 204
        if (existing.Version != command.Version) { return TaxPayErrors.AmountConcurrentChange; }

        var total = TaxPayCountRules.Total(await counts.ReadAsync(command.Year, cancellationToken));
        db.Entry(existing).Property(r => r.Version).OriginalValue = command.Version;
        db.TaxPayAmountChanges.Add(existing.Remove(actor, total, clock.GetUtcNow()));
        db.TaxPayAmounts.Remove(existing);

        var reopened = await db.ReopenPayYearAsync(command.Year, cancellationToken);

        var saved = await db.SavePayOrConflictAsync(TaxPayErrors.AmountConcurrentChange, cancellationToken);
        if (saved.IsError) { return saved.Errors; }

        await PayAlerts.EnqueueFiledCheckAsync(reader, scheduler, command.Year, command.BowlerId, cancellationToken);
        logger.LogTaxPayAmountRemoved(command.BowlerId, command.Year, reopened);
        return Result.Deleted;
    }
}

internal static partial class RemoveTaxPayAmountLogMessages
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Bowler {BowlerId}: pay of tax year {Year} removed. Year reopened: {YearReopened}.")]
    public static partial void LogTaxPayAmountRemoved(this ILogger<RemoveTaxPayAmountCommandHandler> logger, BowlerId bowlerId, int year, bool yearReopened);
}