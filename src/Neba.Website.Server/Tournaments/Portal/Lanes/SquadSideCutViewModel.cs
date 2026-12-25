namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>One of the tournament's side cuts, as the squad's counts show it.</summary>
public sealed record SquadSideCutViewModel
{
    /// <summary>The side cut's name.</summary>
    public required string Name { get; init; }

    /// <summary>The side cut's color.</summary>
    public required string Color { get; init; }

    /// <summary>1 is placed first. Side cuts with the same priority are combined.</summary>
    public required int Priority { get; init; }

    /// <summary>The order among combined side cuts.</summary>
    public required int DisplayOrder { get; init; }
}
