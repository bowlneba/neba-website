using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Memberships.ListMembershipYears;

namespace Neba.Website.Server.Management.Bowlers.Membership;

/// <summary>The membership pages' wording and formats.</summary>
internal static class MembershipDisplay
{
    /// <summary>The types the filter offers: active ones first.</summary>
    public static readonly IReadOnlyList<MembershipType> YearlyTypes =
        [.. MembershipType.List
            .Where(type => type.Kind == MembershipKind.Yearly)
            .OrderByDescending(type => type.Active)
            .ThenBy(type => type.LegacyId)];

    public static string Year(int year) => year.ToString(CultureInfo.InvariantCulture);

    public static string Number(int value) => value.ToString("N0", DisplayCulture.English);

    /// <summary>The words beside the total.</summary>
    public static string Standing(int year, int total, int? priorTotal)
    {
        var members = "member".ToQuantity(total, ShowQuantityAs.None) + " in " + Year(year);

        return priorTotal switch
        {
            null => members + ". No " + Year(year - 1) + " memberships to compare.",
            { } prior when prior == total => members + ", the same as " + Year(year - 1) + " on the same date",
            { } prior => members + ", " + Number(Math.Abs(total - prior)) + (total > prior ? " ahead of " : " behind ")
                + Year(year - 1) + " on the same date"
        };
    }

    public static string NoMembers(int year) => "No " + Year(year) + " memberships yet.";

    /// <summary>The words when the filter hides every type.</summary>
    public const string AllTypesOffMessage = "No members to show. Turn on a membership type.";

    /// <summary>Why nobody is on the not renewed list.</summary>
    public static string NobodyToList(int year, MembershipYearResponse? priorYear)
        => priorYear switch
        {
            null => "There are no " + Year(year - 1) + " memberships to renew.",
            { HasSeasonStatistics: false } => "No tournament statistics for " + Year(year - 1) + ", so no one can be listed.",
            _ => "Everyone who bowled 3 or more tournaments in " + Year(year - 1) + " has renewed."
        };
}