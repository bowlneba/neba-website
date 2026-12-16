namespace Neba.Api.Contracts.TaxReporting.GetTaxFiling;

/// <summary>A filing action and its results.</summary>
public sealed record TaxFilingResponse
{
    /// <summary>The filing.</summary>
    /// <example>01000000000000000000000004</example>
    public required string FilingId { get; init; }

    /// <summary>What was asked.</summary>
    /// <example>prepare</example>
    public required string Kind { get; init; }

    /// <summary>How far it has got.</summary>
    /// <example>completed</example>
    public required string State { get; init; }

    /// <summary>Why it failed.</summary>
    /// <example>noCredit</example>
    public string? FailureCode { get; init; }

    /// <summary>How many returns it covers.</summary>
    /// <example>30</example>
    public required int ReturnCount { get; init; }

    /// <summary>Each return it covers.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<TaxFilingResultResponse> Returns { get; init; }
}
