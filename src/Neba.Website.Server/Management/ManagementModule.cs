using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management;

/// <summary>
/// One module of the Management Portal: its place in the sidebar, the addresses it owns and the permission that opens it.
/// </summary>
internal sealed record ManagementModule
{
    public required string Name { get; init; }

    /// <summary>One of <see cref="ManagementGroups"/>, or null for a link of its own below a dividing line.</summary>
    public string? Group { get; init; }

    /// <summary>The module's first page. It owns this address and every address below it.</summary>
    public required string Route { get; init; }

    /// <summary>A Material Symbols name.</summary>
    public required string Icon { get; init; }

    /// <summary>The module's view permission. Actions inside the module check their own permission as well.</summary>
    public required Permissions Permission { get; init; }

    public bool Owns(string route)
        => route.Equals(Route, StringComparison.OrdinalIgnoreCase)
            || route.StartsWith(Route + "/", StringComparison.OrdinalIgnoreCase);
}