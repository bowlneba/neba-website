namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What a change of tournament type did to its side cuts.</summary>
public enum SideCutTypeChange
{
    /// <summary>The side cuts are as they were.</summary>
    Unchanged,

    /// <summary>The new type's starting side cuts replaced them.</summary>
    Replaced,

    /// <summary>They were deleted, because the new type is a team type.</summary>
    Deleted
}
