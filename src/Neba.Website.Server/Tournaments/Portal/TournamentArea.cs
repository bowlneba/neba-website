using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// One area of the Tournament Portal: its place in the sidebar, the addresses it owns and the permission that opens it.
/// </summary>
internal sealed record TournamentArea
{
    public required string Name { get; init; }

    /// <summary>One of <see cref="TournamentAreaGroups"/>, or null for a link of its own under Overview.</summary>
    public string? Group { get; init; }

    /// <summary>The area's address after <c>/portal/</c>. It owns this address and every address below it.</summary>
    public required string Path { get; init; }

    /// <summary>
    /// True when the area is about one squad. It then also owns <c>squads/{squad}/{Path}</c>, and <see cref="Path"/> on
    /// its own leads to the squad to show first.
    /// </summary>
    public bool IsPerSquad { get; init; }

    /// <summary>True for a sample area that is not real yet.</summary>
    public bool IsPlaceholder { get; init; }

    /// <summary>Left out of the sidebar for a team tournament.</summary>
    public bool HiddenForTeams { get; init; }

    /// <summary>A Material Symbols name.</summary>
    public required string Icon { get; init; }

    /// <summary>The area's view permission. Actions inside the area check their own permission as well.</summary>
    public required Permissions Permission { get; init; }

    /// <summary>The area's address, for <paramref name="squadId"/> when the area is about one squad and one is known.</summary>
    public string Href(string tournamentId, string? squadId = null)
        => IsPerSquad && squadId is not null
            ? $"{TournamentPortal.HomeHref(tournamentId)}/{TournamentPortal.SquadsSegment}/{Uri.EscapeDataString(squadId)}/{Path}"
            : $"{TournamentPortal.HomeHref(tournamentId)}/{Path}";

    public bool Owns(string areaPath)
    {
        if (IsPerSquad && TournamentPortal.SquadIn(areaPath) is not null)
        {
            // What follows "squads/{squad}/".
            return IsAtOrBelow(areaPath.Split('/', 3)[2]);
        }

        return IsAtOrBelow(areaPath);
    }

    private bool IsAtOrBelow(string path)
        => path.Equals(Path, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(Path + "/", StringComparison.OrdinalIgnoreCase);
}