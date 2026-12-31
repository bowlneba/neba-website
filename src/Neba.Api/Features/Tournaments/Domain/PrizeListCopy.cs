using Ardalis.SmartEnum;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Which copy of the prize list an artifact is.</summary>
public sealed class PrizeListCopy : SmartEnum<PrizeListCopy>
{
    /// <summary>The public list.</summary>
    public static readonly PrizeListCopy Public = new("Public", 1, "Prize List", ArtifactCategory.Results, ArtifactAudience.Public);

    /// <summary>The staff-only USBC copy.</summary>
    public static readonly PrizeListCopy Usbc = new("Usbc", 2, "Prize List (USBC)", ArtifactCategory.Usbc, ArtifactAudience.StaffOnly);

    private PrizeListCopy(string name, int value, string title, ArtifactCategory category, ArtifactAudience audience)
        : base(name, value)
        => (Title, Category, Audience) = (title, category, audience);

    /// <summary>The artifact name.</summary>
    public string Title { get; }

    /// <summary>Where it is listed.</summary>
    public ArtifactCategory Category { get; }

    /// <summary>Who can see it.</summary>
    public ArtifactAudience Audience { get; }
}
