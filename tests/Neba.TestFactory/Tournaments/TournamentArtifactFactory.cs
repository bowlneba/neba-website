using Bogus;

using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Storage;

namespace Neba.TestFactory.Tournaments;

public static class TournamentArtifactFactory
{
    public const string ValidName = "Cut sheet";
    public const string ValidContainer = "bowlneba-private";
    public const string ValidPath = "uploads/tournaments/artifacts/cut-sheet.pdf";
    public const string ValidContentType = "application/pdf";
    public const string ValidAddedBy = "staff@bowlneba.com";
    public static readonly DateTimeOffset ValidAddedAtUtc = new(2026, 12, 1, 15, 0, 0, TimeSpan.Zero);

    public static StoredFile CreateFile(
        string? container = null,
        string? path = null,
        string? contentType = null,
        long? sizeInBytes = null)
        => StoredFileFactory.Create(
            container ?? ValidContainer,
            path ?? ValidPath,
            contentType ?? ValidContentType,
            sizeInBytes);

    public static TournamentArtifact Create(
        TournamentId? tournamentId = null,
        string? name = null,
        ArtifactCategory? category = null,
        ArtifactAudience? audience = null,
        SquadId? squadId = null,
        StoredFile? file = null,
        string? addedBy = null,
        DateTimeOffset? addedAtUtc = null)
    {
        var result = TournamentArtifact.Create(
            tournamentId ?? TournamentId.New(),
            TournamentArtifactDetailsFactory.Create(name, category, audience, squadId),
            file ?? CreateFile(),
            squadId is { } id ? [id] : [],
            addedBy ?? ValidAddedBy,
            addedAtUtc ?? ValidAddedAtUtc);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create tournament artifact: {result.Errors[0].Description}")
            : result.Value;
    }

    public static TournamentArtifact CreateFromReport(
        TournamentId? tournamentId = null,
        FinalsReport? report = null,
        StoredFile? file = null,
        DateTimeOffset? addedAtUtc = null)
        => TournamentArtifact.CreateFromReport(
            tournamentId ?? TournamentId.New(),
            report ?? FinalsReport.CutSheet,
            file ?? CreateFile(),
            addedAtUtc ?? ValidAddedAtUtc);

    public static IReadOnlyCollection<TournamentArtifact> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count)
            .Select(_ => Create(
                tournamentId: new TournamentId(Ulid.BogusString(faker)),
                name: faker.Random.Words(3),
                category: faker.PickRandom<ArtifactCategory>(ArtifactCategory.List),
                audience: faker.PickRandom<ArtifactAudience>(ArtifactAudience.List),
                file: CreateFile(path: $"uploads/tournaments/artifacts/{faker.Random.Guid()}.pdf"),
                addedAtUtc: ValidAddedAtUtc.AddMinutes(faker.Random.Int(0, 10000))))];
    }
}