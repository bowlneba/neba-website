namespace Neba.Api.Contracts.Fines;

/// <summary>Limits on what staff can enter for a fine.</summary>
public static class FineLimits
{
    /// <summary>The largest amount a fine can be.</summary>
    public const decimal MaxAmount = 9_999.99m;
    /// <summary>The longest name in the list of fines.</summary>
    public const int MaxNameLength = 63;
    /// <summary>The longest description in the list of fines.</summary>
    public const int MaxDescriptionLength = 500;
    /// <summary>The longest note or waive reason.</summary>
    public const int MaxNoteLength = 500;
}
