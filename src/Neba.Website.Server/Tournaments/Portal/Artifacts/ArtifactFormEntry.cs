using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.Website.Server.Tournaments.Portal.Artifacts;

/// <summary>What the dialog saves. File is null on an edit.</summary>
public sealed record ArtifactFormEntry(TournamentArtifactInput Artifact, TournamentArtifactFile? File);
