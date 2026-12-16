using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.ChangeLegalName;

/// <summary>The new name and why.</summary>
public sealed record ChangeLegalNameInput
{
    /// <summary>Legal first name.</summary>
    /// <example>Marcus</example>
    [PrivateData]
    public required string FirstName { get; init; }

    /// <summary>Legal middle name.</summary>
    /// <example>James</example>
    [PrivateData]
    public string? MiddleName { get; init; }

    /// <summary>Legal last name.</summary>
    /// <example>Pell</example>
    [PrivateData]
    public required string LastName { get; init; }

    /// <summary>Name suffix.</summary>
    /// <example>Jr.</example>
    [PrivateData]
    public string? Suffix { get; init; }

    /// <summary>The name the bowler goes by. Blank clears it.</summary>
    /// <example>Marc</example>
    [PrivateData]
    public string? Nickname { get; init; }

    /// <summary>Why.</summary>
    /// <example>Checked against a signed W-9.</example>
    [PrivateData]
    public required string Reason { get; init; }

    /// <summary>The version read, so an old read is refused.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }
}