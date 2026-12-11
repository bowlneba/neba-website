using Neba.Api.Features.Seasons.Domain;

namespace Neba.Api.Features.Memberships.Domain;

/// <summary>The season whose tournaments count for a membership year.</summary>
internal static class MembershipSeason
{
    /// <summary>The season that ends in the year; if none does, the one that covers it; else null.</summary>
    public static SeasonId? For(IReadOnlyCollection<(SeasonId Id, DateOnly StartDate, DateOnly EndDate)> seasons, int year)
    {
        var ordered = seasons.OrderByDescending(season => season.EndDate).ToArray();

        var match = ordered.Where(season => season.EndDate.Year == year)
            .Concat(ordered.Where(season => season.StartDate.Year <= year && year <= season.EndDate.Year))
            .Take(1)
            .ToArray();

        return match.Length == 0 ? null : match[0].Id;
    }
}
