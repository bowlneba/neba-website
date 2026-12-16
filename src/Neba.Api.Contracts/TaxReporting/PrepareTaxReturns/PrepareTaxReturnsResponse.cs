namespace Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;

/// <summary>The queued preparation.</summary>
public sealed record PrepareTaxReturnsResponse
{
    /// <summary>The filing to watch.</summary>
    /// <example>01000000000000000000000004</example>
    public required string FilingId { get; init; }

    /// <summary>How many drafts are being created.</summary>
    /// <example>30</example>
    public required int ReturnCount { get; init; }
}
