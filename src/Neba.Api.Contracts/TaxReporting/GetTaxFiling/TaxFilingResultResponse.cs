namespace Neba.Api.Contracts.TaxReporting.GetTaxFiling;

/// <summary>One return in a filing.</summary>
public sealed record TaxFilingResultResponse
{
    /// <summary>The return.</summary>
    /// <example>01000000000000000000000003</example>
    public required string ReturnId { get; init; }

    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000001</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Smith, Pat</example>
    public required string BowlerName { get; init; }

    /// <summary>The return's status.</summary>
    /// <example>prepared</example>
    public required string Status { get; init; }

    /// <summary>TaxBandits' error code.</summary>
    /// <example>R00-000024</example>
    public string? ErrorCode { get; init; }

    /// <summary>The field TaxBandits named.</summary>
    /// <example>FirstNm</example>
    public string? ErrorField { get; init; }
}
