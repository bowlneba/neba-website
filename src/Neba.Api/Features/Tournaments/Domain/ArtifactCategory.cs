using Ardalis.SmartEnum;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What a tournament artifact is about.</summary>
public sealed class ArtifactCategory : SmartEnum<ArtifactCategory>
{
    /// <summary>Results.</summary>
    public static readonly ArtifactCategory Results = new(ArtifactCategoryNames.Results, ArtifactCategoryValues.Results);

    /// <summary>Financial.</summary>
    public static readonly ArtifactCategory Financial = new(ArtifactCategoryNames.Financial, ArtifactCategoryValues.Financial);

    /// <summary>Usbc.</summary>
    public static readonly ArtifactCategory Usbc = new(ArtifactCategoryNames.Usbc, ArtifactCategoryValues.Usbc);

    private ArtifactCategory(string name, int value) : base(name, value) { }
}
