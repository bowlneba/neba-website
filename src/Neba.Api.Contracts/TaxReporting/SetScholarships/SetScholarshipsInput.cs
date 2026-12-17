namespace Neba.Api.Contracts.TaxReporting.SetScholarships;

/// <summary>The prizes to mark or clear.</summary>
public sealed record SetScholarshipsInput
{
    /// <summary>One entry per tournament that changes.</summary>
    public required IReadOnlyCollection<ScholarshipMarkInput> Marks { get; init; }
}
