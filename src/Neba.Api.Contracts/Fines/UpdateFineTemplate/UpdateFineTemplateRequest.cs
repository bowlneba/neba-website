namespace Neba.Api.Contracts.Fines.UpdateFineTemplate;

/// <summary>Changes, retires or brings back an entry in the list of fines.</summary>
public sealed record UpdateFineTemplateRequest
{
    /// <summary>The entry's ID, from the route.</summary>
    /// <example>01MAJNHX00GSTKNDXGQV1KTCZM</example>
    public required string FineTemplateId { get; init; }

    /// <summary>The version read with the entry.</summary>
    /// <example>731</example>
    public required uint Version { get; init; }

    /// <summary>The new details.</summary>
    public required FineTemplateInput FineTemplate { get; init; }

    /// <summary>Whether it can no longer be given.</summary>
    /// <example>false</example>
    public required bool IsRetired { get; init; }
}
