using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

internal sealed class MarkTaxPayCompleteCommandHandler(
    AppDbContext db, TaxPayEntryCountReader counts, TaxPayReader reader, TaxPayLock payLock,
    TimeProvider clock, ILogger<MarkTaxPayCompleteCommandHandler> logger)
    : ICommandHandler<MarkTaxPayCompleteCommand, CompletedTaxPayDto>
{
    public async Task<ErrorOr<CompletedTaxPayDto>> HandleAsync(MarkTaxPayCompleteCommand command, CancellationToken cancellationToken)
    {
        if (command.Caller.UserId is not { } userId) { return TaxPayErrors.NotAuthorized; }
        var actor = new FilingActor(userId.ToString(), command.Caller.Name, null);

        // Held to the end of the save, so no other pay write of the year runs between the reads and it.
        using var held = await payLock.AcquireAsync(command.Year, cancellationToken);
        if (held is null) { return TaxPayErrors.YearConcurrentChange; }

        // Already complete: the repeat succeeds unchanged.
        var existing = await reader.ReadYearAsync(command.Year, cancellationToken);
        if (existing is not null) { return new CompletedTaxPayDto(existing.CompletedByName, existing.CompletedAtUtc); }

        var facts = await counts.ReadAsync(command.Year, cancellationToken);
        var countsWhenSet = await reader.ListEntryCountsWhenSetAsync(command.Year, cancellationToken);
        var hasWarnings = TaxPayCountRules.HasWarnings(facts, countsWhenSet);

        var marked = TaxPayYear.MarkComplete(command.Year, actor, clock.GetUtcNow(), hasWarnings, command.AcknowledgeWarnings);
        if (marked.IsError) { return marked.Errors; }

        db.TaxPayYears.Add(marked.Value);
        var saved = await db.SavePayOrConflictAsync(TaxPayErrors.YearConcurrentChange, cancellationToken);   // a simultaneous mark hits the key
        if (saved.IsError) { return saved.Errors; }

        logger.LogTaxPayCompleted(command.Year, hasWarnings, command.AcknowledgeWarnings);
        return new CompletedTaxPayDto(marked.Value.CompletedByName, marked.Value.CompletedAtUtc);
    }
}

internal static partial class MarkTaxPayCompleteLogMessages
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Pay of tax year {Year} marked complete. Warnings: {HadWarnings}, acknowledged: {Acknowledged}.")]
    public static partial void LogTaxPayCompleted(this ILogger<MarkTaxPayCompleteCommandHandler> logger, int year, bool hadWarnings, bool acknowledged);
}