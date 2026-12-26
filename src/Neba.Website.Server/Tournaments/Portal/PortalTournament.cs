using System.Globalization;

using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// What the portal's frame and overview show of a tournament. It leaves out the lane pattern, which the API returns to
/// staff before bowlers may see it and which needs its own permission, and the reservations, which are a placeholder.
/// </summary>
public sealed record PortalTournament
{
    /// <summary>The tournament's ID.</summary>
    public required string Id { get; init; }

    /// <summary>The tournament's public name.</summary>
    public required string Name { get; init; }

    /// <summary>The first day.</summary>
    public required DateOnly StartDate { get; init; }

    /// <summary>The last day, which is the first day for a one-day tournament.</summary>
    public required DateOnly EndDate { get; init; }

    /// <summary>The format's name, for example "Singles".</summary>
    public required string TournamentType { get; init; }

    /// <summary>How many bowlers make an entry: 1 for singles.</summary>
    public required int TeamSize { get; init; }

    /// <summary>Scheduled, Completed, Truncated or Cancelled.</summary>
    public required string Status { get; init; }

    /// <summary>The tournament's own logo, then its title sponsor's, then the image for its type.</summary>
    public required string LogoSrc { get; init; }

    /// <summary>The host's name, or null while there is no host.</summary>
    public string? BowlingCenterName { get; init; }

    /// <summary>The host's city.</summary>
    public string? BowlingCenterCity { get; init; }

    /// <summary>The host's state or province.</summary>
    public string? BowlingCenterState { get; init; }

    /// <summary>For example "January 16 to 17, 2027".</summary>
    public string FormatDates()
    {
        var end = EndDate.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);

        if (StartDate == EndDate)
        {
            return end;
        }

        if (StartDate.Year != EndDate.Year)
        {
            return $"{StartDate.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)} to {end}";
        }

        var start = StartDate.ToString("MMMM d", CultureInfo.InvariantCulture);

        return StartDate.Month == EndDate.Month
            ? $"{start} to {EndDate.ToString("d, yyyy", CultureInfo.InvariantCulture)}"
            : $"{start} to {end}";
    }

    internal static PortalTournament From(TournamentDetailViewModel tournament)
        => new()
        {
            Id = tournament.Id,
            Name = tournament.Name,
            StartDate = tournament.StartDate,
            EndDate = tournament.EndDate,
            TournamentType = tournament.TournamentType,
            TeamSize = tournament.TeamSize,
            Status = tournament.Status,
            LogoSrc = tournament.DisplayLogoSrc,
            BowlingCenterName = tournament.BowlingCenterName,
            BowlingCenterCity = tournament.BowlingCenterCity,
            BowlingCenterState = tournament.BowlingCenterState,
        };
}