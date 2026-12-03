using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>Why the sync could not apply part of a Software row's contact details.</summary>
internal enum LegacyContactProblem
{
    AddressUnreadable,
    EmailInvalid,
    StandInChanged,
    StandInWithoutAddress,
    OldAddressReturned
}

internal sealed record LegacyContactResult(bool Changed, IReadOnlyList<LegacyContactProblem> Problems);

internal sealed record LegacyCreatedBowler(Bowler Bowler, IReadOnlyList<LegacyContactProblem> ContactProblems);

// Shared by NewBowlerSyncJob, UpdateBowlerSyncJob and BowlerWeeklySyncJob: how a legacy bowler row's
// coded and free-text columns become website values.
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
                bowler.ChangeAddress(regionOnly);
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

    // The Software's address is taken only when its own text changed since the last sync.
    private static bool ApplyAddress(Bowler bowler, LegacyBowlerRow row, List<LegacyContactProblem> problems)
    {
        var read = LegacyContactMapping.ReadAddress(row);

        // Before the switch on kind, so blank, unreadable and stand-in rows count too.
        var changed = ReportOldAddressReturned(bowler, read.Text ?? string.Empty, problems);

        if (read.Kind == LegacyAddressKind.Blank)
        {
            return changed;
        }

        if (read.Kind == LegacyAddressKind.Unreadable)
        {
            // The saved text stays as the last address applied, so it is not updated here.
            problems.Add(LegacyContactProblem.AddressUnreadable);
            return changed;
        }

        var textChanged = !string.Equals(bowler.LegacyAddressText, read.Text, StringComparison.Ordinal);

        if (read.Kind == LegacyAddressKind.StandIn)
        {
            // A stand-in never replaces the website's address; staff update the website by hand.
            if (bowler.Address is null)
            {
                problems.Add(LegacyContactProblem.StandInWithoutAddress);
            }
            else if (textChanged)
            {
                problems.Add(LegacyContactProblem.StandInChanged);
            }

            if (textChanged)
            {
                changed |= SetLegacyAddressText(bowler, read.Text);
                changed |= ClearSoftwareAddressStatus(bowler);
            }

            return changed;
        }

        // Same text as last time: the website keeps its own, which may be verified or not yet sent.
        if (!textChanged && bowler.Address is not null)
        {
            return changed;
        }

        changed |= SetLegacyAddressText(bowler, read.Text);

        if (bowler.Address is not null
            && string.Equals(LegacyContactMapping.Normalize(bowler.Address), read.Text, StringComparison.Ordinal))
        {
            // Both systems agree, so nothing is outstanding. Coordinates and the mark stay.
            changed |= ClearSoftwareAddressStatus(bowler);
            return changed;
        }

        // A new Address carries no coordinates, so a changed address is no longer verified.
        bowler.ChangeAddress(read.Address!);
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

        bowler.ChangeEmailAddress(email);
        return true;
    }

    /// <summary>Whether the row holds the address that the last send to the Software replaced.</summary>
    public static bool ShowsReplacedAddress(Bowler bowler, LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(bowler);
        ArgumentNullException.ThrowIfNull(row);

        return ShowsReplacedAddress(bowler, LegacyContactMapping.ReadAddress(row).Text ?? string.Empty);
    }

    private static bool ShowsReplacedAddress(Bowler bowler, string text)
        => bowler.SoftwarePreviousAddressText is { } previous
            && string.Equals(previous, text, StringComparison.Ordinal)
            && !string.Equals(bowler.LegacyAddressText ?? string.Empty, text, StringComparison.Ordinal);

    // The Software saves every column at once, so an old screen saved there can bring back the replaced address.
    private static bool ReportOldAddressReturned(Bowler bowler, string text, List<LegacyContactProblem> problems)
    {
        if (!ShowsReplacedAddress(bowler, text))
        {
            return false;
        }

        problems.Add(LegacyContactProblem.OldAddressReturned);
        bowler.ClearSoftwarePreviousAddressText();
        return true;
    }

    private static bool ClearSoftwareAddressStatus(Bowler bowler)
    {
        if (bowler.SoftwareAddressStatus is null)
        {
            return false;
        }

        bowler.ClearSoftwareAddressStatus();
        return true;
    }

    private static bool SetLegacyAddressText(Bowler bowler, string? text)
    {
        if (string.Equals(bowler.LegacyAddressText, text, StringComparison.Ordinal))
        {
            return false;
        }

        bowler.ChangeLegacyAddressText(text);
        return true;
    }
}

internal static partial class LegacyBowlerMappingLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} has contact problem {Problem}.")]
    public static partial void LogLegacyContactProblem(this ILogger logger, int legacyBowlerId, LegacyContactProblem problem);
}