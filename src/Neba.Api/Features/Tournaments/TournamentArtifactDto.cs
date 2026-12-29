namespace Neba.Api.Features.Tournaments;

// Primitives only: cached DTOs never hold SmartEnum instances.
internal sealed record TournamentArtifactDto
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string Audience { get; init; }
    public required string ContentType { get; init; }
    public required long SizeInBytes { get; init; }
    public string? SquadId { get; init; }
    public required DateTimeOffset AddedAtUtc { get; init; }
    public required string AddedBy { get; init; }
}
