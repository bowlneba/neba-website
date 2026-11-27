namespace Neba.Api.Contracts.Series.EditPrizeFund;

/// <summary>Edit prize fund request.</summary>
public sealed record EditPrizeFundRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string Id { get; init; }

    /// <summary>The whole prize fund.</summary>
    public required EditPrizeFundInput PrizeFund { get; init; }
}
