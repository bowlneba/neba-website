using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

internal sealed class MarkTaxPayCompleteCommandHandler(
    AppDbContext db, TaxPayEntryCountReader counts, TaxPayReader reader,
    TimeProvider clock, ILogger<MarkTaxPayCompleteCommandHandler> logger)
    : ICommandHandler<MarkTaxPayCompleteCommand, CompletedTaxPayDto>
{
    public async Task<ErrorOr<CompletedTaxPayDto>> HandleAsync(MarkTaxPayCompleteCommand command, CancellationToken cancellationToken)
    {
        if (command.Caller.UserId is not { } userId) { return TaxPayErrors.NotAuthorized; }
        var actor = new FilingActor(userId.ToString(), command.Caller.Name, null);

        // Already complete: the repeat succeeds unchanged.
        var existing = await reader.ReadYearAsync(command.Year, cancellationToken);
        if (existing is not null) { return new CompletedTaxPayDto(existing.CompletedByName, existing.CompletedAtUtc); }

        var facts = await counts.ReadAsync(command.Year, cancellationToken);
        var total = TaxPayCountRules.Total(facts);
        var hasWarnings = !TaxPayCountRules.IsFinal(facts)
            || TaxPayCountRules.AnyMarked(await reader.ListEntryCountsWhenSetAsync(command.Year, cancellationToken), total);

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
