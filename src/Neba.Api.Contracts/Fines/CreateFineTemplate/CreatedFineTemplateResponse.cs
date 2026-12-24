namespace Neba.Api.Contracts.Fines.CreateFineTemplate;

/// <summary>The entry that was added.</summary>
public sealed record CreatedFineTemplateResponse
{
    /// <summary>The new entry's ID.</summary>
    /// <example>01MAJNHX00GSTKNDXGQV1KTCZM</example>
    public required string Id { get; init; }
}
