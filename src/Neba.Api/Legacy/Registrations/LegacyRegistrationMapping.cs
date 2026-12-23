using System.Globalization;
using System.Text.RegularExpressions;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Registrations;

internal sealed record LegacyCheckInRow(int Id, int BowlerId, int SquadId, bool Paid, string? Assignment, int? MembershipId);

// How a Software check-in's columns become website values.
internal static partial class LegacyRegistrationMapping
{
    public static RegistrationStatus MapStatus(bool paid)
        => paid ? RegistrationStatus.Paid : RegistrationStatus.Reserved;

    // "12A" or "12AA". Null when it cannot be read.
    public static LaneAssignment? MapLane(string? assignment)
    {
        var match = LanePattern().Match(assignment?.Trim() ?? string.Empty);

        if (!match.Success)
        {
            return null;
        }

        var lane = LaneAssignment.Create(
            short.Parse(match.Groups["lane"].Value, CultureInfo.InvariantCulture),
            match.Groups["spot"].Value);

        return lane.IsError ? null : lane.Value;
    }

    [GeneratedRegex(@"\A(?<lane>[0-9]{1,2})(?<spot>[A-Za-z]{1,2})\z", RegexOptions.CultureInvariant)]
    private static partial Regex LanePattern();
}
