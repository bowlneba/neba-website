using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>Why the sync could not apply part of a Software row's contact details.</summary>
internal enum LegacyContactProblem
{
    AddressUnreadable,
    EmailInvalid,
    StandInChanged,
    StandInWithoutAddress
}

internal sealed record LegacyContactResult(bool Changed, IReadOnlyList<LegacyContactProblem> Problems);

internal sealed record LegacyCreatedBowler(Bowler Bowler, IReadOnlyList<LegacyContactProblem> ContactProblems);

// Shared by NewBowlerSyncJob, UpdateBowlerSyncJob and BowlerWeeklySyncJob: how a legacy bowler row's
// coded and free-text columns become website values. Callers log when MapSuffix returns null for a
// non-blank legacy value, since the log message carries each job's own logger type.
internal static class LegacyBowlerMapping
{
    public static Gender? MapGender(int legacyGender)
        => legacyGender switch
        {
            0 => Gender.Male,
            1 => Gender.Female,
            _ => null
        };

    public static DateOnly? MapDateOfBirth(DateTime? legacyDateOfBirth)
        => legacyDateOfBirth.HasValue
            ? DateOnly.FromDateTime(legacyDateOfBirth.Value)
            : null;

    // Blank and whitespace-only values become null, so an empty legacy column never overwrites a real ID.
    public static string? MapUsbcId(string? legacyUsbcId)
        => string.IsNullOrWhiteSpace(legacyUsbcId) ? null : legacyUsbcId.Trim();

    // Legacy Suffix is free text (e.g. "Jr.", "Sr.", "II"); NameSuffix is a closed SmartEnum set
    // whose own Value strings inconsistently carry a trailing period ("Jr.", "Sr." vs. "II", "III").
    // Strip any trailing period from both sides before comparing so "Jr"/"Jr."/"JR." all match
    // NameSuffix.Jr. No match (including a blank/null legacy value) maps to null.
    public static NameSuffix? MapSuffix(string? legacySuffix)
    {
        if (string.IsNullOrWhiteSpace(legacySuffix))
        {
            return null;
        }

        var normalized = legacySuffix.Trim().TrimEnd('.');

        return NameSuffix.List.SingleOrDefault(suffix =>
            string.Equals(suffix.Value.TrimEnd('.'), normalized, StringComparison.OrdinalIgnoreCase));
    }

    // Builds a new Bowler from a Software row: gender, date of birth, suffix, quoted nickname, then address, email and
    // mark (ApplyContact). Logs an unmapped suffix and each contact problem; the caller logs a returned error and alerts.
    public static ErrorOr<LegacyCreatedBowler> CreateBowler(LegacyBowlerRow row, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(logger);

        var suffix = MapSuffix(row.Suffix);
        if (suffix is null && !string.IsNullOrWhiteSpace(row.Suffix))
        {
            logger.LogLegacySuffixUnmapped(row.Id, row.Suffix);
        }

        var (firstName, nickname) = row.FirstName.ExtractQuotedNickname();

        var bowler = Bowler.CreateFromLegacy(
            firstName,
            row.LastName,
            middleName: row.MiddleInitial,
            suffix: suffix,
            nickname: nickname,
            legacyId: row.Id,
            gender: MapGender(row.Gender),
            dateOfBirth: MapDateOfBirth(row.DateOfBirth),
            usbcId: MapUsbcId(row.UsbcId));

        if (bowler.IsError)
        {
            return bowler.Errors;
        }

        var contact = ApplyContact(bowler.Value, row);
        LogContactProblems(logger, row.Id, contact.Problems);

        return new LegacyCreatedBowler(bowler.Value, contact.Problems);
    }

    // Applies a Software row's address, email and deceased mark. The mark goes one way and is applied first; once
    // marked, contact details are no longer taken from the Software, and a marked bowler with no address gets the
    // Software's region. A blank value never removes the website's.
    public static LegacyContactResult ApplyContact(Bowler bowler, LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(bowler);
        ArgumentNullException.ThrowIfNull(row);

        var changed = false;

        // A cleared mark in the Software is not trusted (a later save there drops it), so nothing here un-marks.
        if (row.Deceased && !bowler.IsDeceased)
        {
            bowler.MarkDeceased();
            changed = true;
        }

        if (bowler.IsDeceased)
        {
            if (bowler.Address is null && LegacyContactMapping.ReadRegionOnly(row) is { } regionOnly)
            {
                bowler.Address = regionOnly;
                changed = true;
            }

            return new LegacyContactResult(changed, []);
        }

        List<LegacyContactProblem> problems = [];
        changed |= ApplyAddress(bowler, row, problems);
        changed |= ApplyEmail(bowler, row, problems);

        return new LegacyContactResult(changed, problems);
    }

    public static void LogContactProblems(ILogger logger, int legacyBowlerId, IReadOnlyList<LegacyContactProblem> problems)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(problems);

        foreach (var problem in problems)
        {
            logger.LogLegacyContactProblem(legacyBowlerId, problem);
        }
    }

    private static bool ApplyAddress(Bowler bowler, LegacyBowlerRow row, List<LegacyContactProblem> problems)
    {
        var read = LegacyContactMapping.ReadAddress(row);

        if (read.Kind == LegacyAddressKind.Blank)
        {
            return false;
        }

        if (read.Kind == LegacyAddressKind.Unreadable)
        {
            // The saved text stays as the last address applied, so it is not updated here.
            problems.Add(LegacyContactProblem.AddressUnreadable);
            return false;
        }

        if (read.Kind == LegacyAddressKind.StandIn)
        {
            // A stand-in never replaces the website's address. It is compared with the last synced text, and staff
            // update the website by hand. No saved text with an address present counts as changed.
            if (bowler.Address is null)
            {
                problems.Add(LegacyContactProblem.StandInWithoutAddress);
            }
            else if (!string.Equals(bowler.LegacyAddressText, read.Text, StringComparison.Ordinal))
            {
                problems.Add(LegacyContactProblem.StandInChanged);
            }

            return SetLegacyAddressText(bowler, read.Text);
        }

        var changed = SetLegacyAddressText(bowler, read.Text);

        if (bowler.Address is not null
            && string.Equals(LegacyContactMapping.Normalize(bowler.Address), read.Text, StringComparison.Ordinal))
        {
            return changed;
        }

        // A new Address carries no coordinates, so a changed address is no longer verified.
        bowler.Address = read.Address;
        return true;
    }

    private static bool ApplyEmail(Bowler bowler, LegacyBowlerRow row, List<LegacyContactProblem> problems)
    {
        var read = LegacyContactMapping.ReadEmail(row);

        if (read.Kind == LegacyEmailKind.Invalid)
        {
            problems.Add(LegacyContactProblem.EmailInvalid);
            return false;
        }

        if (read.EmailAddress is not { } email
            || string.Equals(bowler.EmailAddress?.Value, email.Value, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        bowler.EmailAddress = email;
        return true;
    }

    private static bool SetLegacyAddressText(Bowler bowler, string? text)
    {
        if (string.Equals(bowler.LegacyAddressText, text, StringComparison.Ordinal))
        {
            return false;
        }

        bowler.LegacyAddressText = text;
        return true;
    }
}

internal static partial class LegacyBowlerMappingLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} has contact problem {Problem}; the website kept its own value.")]
    public static partial void LogLegacyContactProblem(this ILogger logger, int legacyBowlerId, LegacyContactProblem problem);
}
