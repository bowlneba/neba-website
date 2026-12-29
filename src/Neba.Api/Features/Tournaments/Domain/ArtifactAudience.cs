using Ardalis.SmartEnum;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Who can see a tournament artifact.</summary>
public sealed class ArtifactAudience : SmartEnum<ArtifactAudience>
{
    /// <summary>Public.</summary>
    public static readonly ArtifactAudience Public = new(ArtifactAudienceNames.Public, ArtifactAudienceValues.Public);

    /// <summary>StaffOnly.</summary>
    public static readonly ArtifactAudience StaffOnly = new(ArtifactAudienceNames.StaffOnly, ArtifactAudienceValues.StaffOnly);

    private ArtifactAudience(string name, int value) : base(name, value) { }
}
