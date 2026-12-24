namespace Neba.Api.Contracts.Fines.CreateFineTemplate;

/// <summary>Adds an entry to the list of fines.</summary>
public sealed record CreateFineTemplateRequest
{
    /// <summary>The new entry's details.</summary>
    public required FineTemplateInput FineTemplate { get; init; }
}
