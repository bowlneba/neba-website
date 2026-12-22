using System.Globalization;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>One squad to choose on a page about a squad.</summary>
public sealed record PortalSquad
{
    /// <summary>The squad's ID, which goes in the page's address.</summary>
    public required string Id { get; init; }

    /// <summary>The squad's place in the tournament's running order, from 1.</summary>
    public required int Number { get; init; }

    /// <summary>In the bowling center's own time: a time on its clock, so it carries no offset.</summary>
    public required DateTime StartsAt { get; init; }

    /// <summary>For example "Squad 1".</summary>
    public string Name => $"Squad {Number}";

    /// <summary>For example "Saturday, 10:00 AM".</summary>
    public string When => StartsAt.ToString("dddd, h:mm tt", CultureInfo.InvariantCulture);
}