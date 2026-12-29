namespace Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

internal sealed record TournamentArtifactFileDto(Stream Content, long Length, string ContentType, string FileName);