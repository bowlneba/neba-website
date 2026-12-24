namespace Neba.Api.Contracts.Fines.ListFineTemplates;

/// <summary>An entry in the list of fines.</summary>
public sealed record FineTemplateResponse
{
    /// <summary>The entry's ID.</summary>
    /// <example>01MAJNHX00GSTKNDXGQV1KTCZM</example>
    public required string Id { get; init; }

    /// <summary>What staff pick it by.</summary>
    /// <example>Improper shirt</example>
    public required string Name { get; init; }

    /// <summary>What the bowler did.</summary>
    /// <example>A shirt with no name.</example>
    public required string Description { get; init; }

    /// <summary>What a fine starts at.</summary>
    /// <example>10.00</example>
    public required decimal DefaultAmount { get; init; }

    /// <summary>Whether it can no longer be given.</summary>
    /// <example>false</example>
    public required bool IsRetired { get; init; }

    /// <summary>Whether any bowler was given it. If so it can be retired, not deleted.</summary>
    /// <example>true</example>
    public required bool HasBeenGiven { get; init; }

    /// <summary>The version to send back with a change.</summary>
    /// <example>731</example>
    public required uint Version { get; init; }
}
