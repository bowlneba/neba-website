using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Dapper;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Writes a bowler's verified address to the Software, only while the Software still holds the address last synced.
/// Safe to repeat. Removed at Software sunset.
/// </summary>
internal sealed class SendBowlerAddressToSoftware(
    AppDbContext db,
    LegacyWriteConnectionFactory connectionFactory,
    IKeyedLockProvider lockProvider,
    IManualInterventionNotifier manualInterventionNotifier,
    IJobAttempt jobAttempt,
    TimeProvider timeProvider,
    ILogger<SendBowlerAddressToSoftware> logger)
    : IDomainEventJob<BowlerAddressSendRequested>
{
    internal const string AlertTitle = "Bowler address not sent to the Software";

    internal static readonly TimeSpan LockWait = TimeSpan.FromSeconds(60);

    private const int SaveAttempts = 3;

    internal static string LockKey(BowlerId bowlerId)
        => $"bowler-address-send:{bowlerId}";

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Every Software failure must be sanitized: its message can quote an address.")]
    public async Task HandleAsync(BowlerAddressSendRequested domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        using var actor = LegacyActor.EnterActorScope();
        using var handle = await lockProvider.TryAcquireAsync(LockKey(domainEvent.BowlerId), LockWait, ct)
            ?? throw new InvalidOperationException("Another address send for this bowler holds the lock.");

        // Loaded after the lock, so a run that queued behind another sees what it saved.
        var bowler = await LoadAsync(domainEvent.BowlerId, ct);

        if (bowler is not { IsDeceased: false, LegacyId: { } legacyId, Address: { } address }
            || bowler.SoftwareAddressStatus != SoftwareAddressStatus.Pending
            || LegacyAddressWriteRow.FromAddress(address) is not { } target)
        {
            logger.LogAddressSendNotNeeded(domainEvent.BowlerId);
            return;
        }

        if (!target.FitsSoftwareColumns)
        {
            // Alert before saving: once the status is saved, a retry stops above and would never alert.
            await NotifyAsync(legacyId, "TooLong", errorNumber: null, ct);
            await MarkIfCurrentAsync(bowler.Id, target, (current, now) => current.MarkSoftwareSendTooLong(now), ct);
            return;
        }

        WriteResult result;

        try
        {
            result = await WriteAsync(legacyId, bowler.LegacyAddressText, target, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var failure = LegacyAddressWriteException.Sanitize(exception);
            logger.LogAddressSendFailed(legacyId, exception.GetType().Name, failure.ErrorNumber);

            if (!jobAttempt.IsFinal)
            {
                throw failure;
            }

            // Returns instead of throwing, so this alert is the only one.
            if (await MarkIfCurrentAsync(bowler.Id, target, (current, now) => current.MarkSoftwareSendFailed(now), ct))
            {
                await NotifyAsync(legacyId, "Failed", failure.ErrorNumber, ct);
            }

            return;
        }

        switch (result.Outcome)
        {
            case WriteOutcome.Written:
                await RecordWrittenAsync(bowler.Id, target, result.ReplacedText, ct);
                logger.LogAddressSent(legacyId);
                break;
            case WriteOutcome.Missing:
                await NotifyAsync(legacyId, "MissingRow", errorNumber: null, ct);
                await MarkIfCurrentAsync(bowler.Id, target, (current, now) => current.MarkSoftwareSendFailed(now), ct);
                break;
            default:
                logger.LogAddressChangedInSoftware(legacyId);
                await MarkIfCurrentAsync(
                    bowler.Id, target, (current, now) => current.MarkSoftwareSendChangedInSoftware(now), ct);
                break;
        }
    }

    private async Task<WriteResult> WriteAsync(
        int legacyId, string? syncedText, LegacyAddressWriteRow target, CancellationToken ct)
    {
        await using var connection = connectionFactory.Create();

        var current = await ReadAsync(connection, legacyId, ct);

        if (current is null)
        {
            return new(WriteOutcome.Missing);
        }

        if (current.Deceased)
        {
            return new(WriteOutcome.ChangedInSoftware);
        }

        if (target.IsHeldBy(current))
        {
            return new(WriteOutcome.Written);
        }

        var mayWrite = current.IsBlank
            || string.Equals(current.Text, syncedText, StringComparison.Ordinal)
            // Same text, different coordinates or verified mark.
            || string.Equals(current.Text, target.Text, StringComparison.Ordinal);

        if (!mayWrite)
        {
            return new(WriteOutcome.ChangedInSoftware);
        }

        // The raw values just read are in the WHERE, so a change in between writes nothing.
        const string updateSql = """
            UPDATE
                Bowlers
            SET
                MailingAddress_Street = @Street,
                MailingAddress_City = @City,
                MailingAddress_State = @State,
                MailingAddress_Zip = @Zip,
                MailingAddress_Latitude = @Latitude,
                MailingAddress_Longitude = @Longitude,
                MailingAddress_Verified = @Verified
            WHERE
                Id = @Id
                AND MailingAddress_Street = @CurrentStreet
                AND MailingAddress_City = @CurrentCity
                AND MailingAddress_State = @CurrentState
                AND MailingAddress_Zip = @CurrentZip
                AND Deceased = 0
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            updateSql,
            new
            {
                Id = legacyId,
                target.Street,
                target.City,
                target.State,
                target.Zip,
                target.Latitude,
                target.Longitude,
                LegacyAddressWriteRow.Verified,
                CurrentStreet = current.Street,
                CurrentCity = current.City,
                CurrentState = current.State,
                CurrentZip = current.Zip
            },
            cancellationToken: ct));
#pragma warning restore DAP005

        if (updated == 1)
        {
            return new(WriteOutcome.Written, current.IsBlank ? string.Empty : current.Text);
        }

        var after = await ReadAsync(connection, legacyId, ct);

        return new(after is { Deceased: false } && target.IsHeldBy(after)
            ? WriteOutcome.Written
            : WriteOutcome.ChangedInSoftware);
    }

    private static async Task<LegacySoftwareAddressRow?> ReadAsync(DbConnection connection, int legacyId, CancellationToken ct)
    {
#pragma warning disable DAP005
        return await connection.QuerySingleOrDefaultAsync<LegacySoftwareAddressRow>(new CommandDefinition(
            $"""
            SELECT
                {LegacySoftwareAddressRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """,
            new { Id = legacyId },
            cancellationToken: ct));
#pragma warning restore DAP005
    }

    private Task<bool> RecordWrittenAsync(
        BowlerId bowlerId, LegacyAddressWriteRow written, string? replacedText, CancellationToken ct)
        => SaveAsync(
            bowlerId,
            bowler =>
            {
                // Recorded even when the website moved on: the Software now holds this text.
                bowler.RecordSoftwareAddressWritten(written.Text, replacedText, IsStillCurrent(bowler, written));
                return true;
            },
            ct);

    private Task<bool> MarkIfCurrentAsync(
        BowlerId bowlerId, LegacyAddressWriteRow target, Action<Bowler, DateTimeOffset> mark, CancellationToken ct)
        => SaveAsync(
            bowlerId,
            bowler =>
            {
                // A newer save owns the status.
                if (!IsStillCurrent(bowler, target))
                {
                    return false;
                }

                mark(bowler, timeProvider.GetUtcNow());
                return true;
            },
            ct);

    private static bool IsStillCurrent(Bowler bowler, LegacyAddressWriteRow target)
        => bowler.SoftwareAddressStatus == SoftwareAddressStatus.Pending
            && bowler.Address is { } address
            && LegacyAddressWriteRow.FromAddress(address) == target;

    // Reloads and applies again when another writer moved the row version. False when there was nothing to save.
    private async Task<bool> SaveAsync(BowlerId bowlerId, Func<Bowler, bool> apply, CancellationToken ct)
    {
        var attempt = 0;

        while (true)
        {
            attempt++;
            db.ChangeTracker.Clear();
            var bowler = await LoadAsync(bowlerId, ct);

            if (bowler is null || !apply(bowler))
            {
                return false;
            }

            try
            {
                await db.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateConcurrencyException exception) when (attempt < SaveAttempts)
            {
                logger.LogAddressSendSaveConflict(exception, bowlerId, attempt);
            }
        }
    }

    private Task<Bowler?> LoadAsync(BowlerId bowlerId, CancellationToken ct)
        => db.Bowlers.SingleOrDefaultAsync(bowler => bowler.Id == bowlerId, ct);

    // Legacy ID and reason only, never an address.
    private Task NotifyAsync(int legacyId, string reason, int? errorNumber, CancellationToken ct)
    {
        var fields = new Dictionary<string, string>
        {
            ["LegacyBowlerId"] = legacyId.ToString(CultureInfo.InvariantCulture),
            ["Reason"] = reason
        };

        if (errorNumber is { } number)
        {
            fields["SqlErrorNumber"] = number.ToString(CultureInfo.InvariantCulture);
        }

        return manualInterventionNotifier.NotifyAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                AlertTitle,
                "A verified address was saved on the website but not in the Software. "
                + "Failed: use Try again under Bowlers > Addresses. TooLong: shorten the address there. "
                + "MissingRow: the Software has no bowler with this ID.",
                fields),
            ct);
    }

    // ReplacedText is set only when this run wrote over the row.
    private sealed record WriteResult(WriteOutcome Outcome, string? ReplacedText = null);

    private enum WriteOutcome
    {
        Written,
        Missing,
        ChangedInSoftware
    }
}

internal static partial class SendBowlerAddressToSoftwareLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "No address send needed for bowler {BowlerId}.")]
    public static partial void LogAddressSendNotNeeded(this ILogger<SendBowlerAddressToSoftware> logger, BowlerId bowlerId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Address written to the Software for legacy bowler {LegacyBowlerId}.")]
    public static partial void LogAddressSent(this ILogger<SendBowlerAddressToSoftware> logger, int legacyBowlerId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Address not written: the Software's address changed for legacy bowler {LegacyBowlerId}.")]
    public static partial void LogAddressChangedInSoftware(this ILogger<SendBowlerAddressToSoftware> logger, int legacyBowlerId);

    // No exception parameter: its message can quote an address.
    [LoggerMessage(Level = LogLevel.Error, Message = "Writing the address of legacy bowler {LegacyBowlerId} failed ({ExceptionType}, SQL error {ErrorNumber}).")]
    public static partial void LogAddressSendFailed(
        this ILogger<SendBowlerAddressToSoftware> logger, int legacyBowlerId, string exceptionType, int? errorNumber);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bowler {BowlerId} changed while saving its send state (attempt {Attempt}); reloading.")]
    public static partial void LogAddressSendSaveConflict(
        this ILogger<SendBowlerAddressToSoftware> logger, Exception exception, BowlerId bowlerId, int attempt);
}