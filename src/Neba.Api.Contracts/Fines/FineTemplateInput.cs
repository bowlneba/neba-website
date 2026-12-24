namespace Neba.Api.Contracts.Fines;

/// <summary>The details of an entry in the list of fines, as sent to add or change one.</summary>
public sealed record FineTemplateInput
{
    /// <summary>At most 63 characters.</summary>
    /// <example>Improper shirt</example>
    public required string Name { get; init; }

    /// <summary>At most 500 characters.</summary>
    /// <example>A shirt with no name.</example>
    public required string Description { get; init; }

    /// <summary>Above zero, in whole cents, at most 9999.99.</summary>
    /// <example>10.00</example>
    public required decimal DefaultAmount { get; init; }
}
