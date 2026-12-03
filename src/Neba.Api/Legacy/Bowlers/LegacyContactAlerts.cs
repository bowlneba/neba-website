using System.Globalization;

using Neba.Api.Discord;

namespace Neba.Api.Legacy.Bowlers;

// The staff alert for contact problems. Names legacy bowler IDs and the reason only, never an address or email.
internal static class LegacyContactAlerts
{
    public const string Title = "Bowler contact details need a person";

    public const string Body =
        "These legacy bowlers need a person to check their contact details; the rest of each bowler saved. "
        + "AddressUnreadable: the website kept its own address; fix it in the Software. "
        + "EmailInvalid: the website kept its own email; fix it in the Software. "
        + "StandInChanged: the ZIP 99999 address changed in the Software; update the website by hand. "
        + "StandInWithoutAddress: the Software has a ZIP 99999 address and the website has none; enter it by hand. "
        + "OldAddressReturned: the Software shows again an address the website had replaced, perhaps from an old screen "
        + "saved there; check which is right and verify the address again.";

    public static DiscordAlert Create(int legacyBowlerId, IReadOnlyList<LegacyContactProblem> problems)
    {
        var fields = new Dictionary<string, string>();
        AddFields(fields, [.. problems.Select(problem => (legacyBowlerId, problem))]);

        return new DiscordAlert(DiscordAlertSeverity.Warning, Title, Body, fields);
    }

    // One field per reason, listing the legacy bowler IDs.
    public static void AddFields(
        IDictionary<string, string> fields, IReadOnlyCollection<(int LegacyBowlerId, LegacyContactProblem Problem)> issues)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(issues);

        foreach (var group in issues.GroupBy(issue => issue.Problem).OrderBy(group => group.Key))
        {
            fields[group.Key.ToString()] = DiscordFieldFormatter.JoinLines(
                [.. group.Select(issue => issue.LegacyBowlerId).Distinct().Order()
                    .Select(id => id.ToString(CultureInfo.InvariantCulture))]);
        }
    }
}