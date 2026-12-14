using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.GetTaxProfile;

/// <summary>A bowler's tax record. Never holds SSN digits.</summary>
public sealed record TaxProfileResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>Whether the bowler has a record in the Software.</summary>
    /// <example>true</example>
    public required bool HasSoftwareRecord { get; init; }

    /// <summary>Legal first name.</summary>
    /// <example>Marcus</example>
    [PersonalData]
    public required string FirstName { get; init; }

    /// <summary>Legal last name.</summary>
    /// <example>Pell</example>
    [PersonalData]
    public required string LastName { get; init; }

    /// <summary>Legal middle name.</summary>
    /// <example>James</example>
    [PersonalData]
    public string? MiddleName { get; init; }

    /// <summary>The name the bowler goes by.</summary>
    /// <example>Marc</example>
    [PrivateData]
    public string? Nickname { get; init; }

    /// <summary>Name suffix.</summary>
    /// <example>Jr.</example>
    [PersonalData]
    public string? Suffix { get; init; }

    /// <summary>The TIN status.</summary>
    /// <example>failed</example>
    public required string Status { get; init; }

    /// <summary>Who owns the name and SSN.</summary>
    /// <example>Software</example>
    public required string Owner { get; init; }

    /// <summary>Checks left for this SSN.</summary>
    /// <example>2</example>
    public required int TriesLeft { get; init; }

    /// <summary>When another check is allowed, when none is left.</summary>
    /// <example>2026-12-05T12:00:00+00:00</example>
    public DateTimeOffset? CanTryAgainAtUtc { get; init; }

    /// <summary>Why the last check did not settle.</summary>
    /// <example>NoCredit</example>
    public string? LastErrorCode { get; init; }

    /// <summary>Fields the Software differs on.</summary>
    /// <example>["lastName"]</example>
    public required IReadOnlyCollection<string> Differences { get; init; }

    /// <summary>The verification; null when not verified.</summary>
    /// <example>null</example>
    public TaxVerificationResponse? Verification { get; init; }

    /// <summary>Actions staff took, newest first.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<TaxHistoryResponse> History { get; init; }

    /// <summary>Send this back with a change, so an old read is refused.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }
}