namespace Neba.Api.Contracts.Series.SetFinaleOrder;

/// <summary>The Finale finishing order.</summary>
public sealed record SetFinaleOrderInput
{
    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }

    /// <summary>Exactly the current finalists, first place first.</summary>
    public required IReadOnlyList<string> BowlerIds { get; init; }

    /// <summary>Confirms changing the order of an Official Finale, which clears the finalist payouts.</summary>
    /// <example>false</example>
    public bool ConfirmChangeOfficial { get; init; }
}
