namespace Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

internal sealed record TournamentArtifactFileDto(byte[] Content, string ContentType, string FileName);
