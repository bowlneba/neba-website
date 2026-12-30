using Neba.Api.Contracts.Tournaments.TournamentReports;

namespace Neba.TestFactory.Tournaments;

public static class SavedReportResponseFactory
{
    public const string ValidArtifactId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public static readonly DateTimeOffset ValidSavedAtUtc = new(2027, 7, 11, 22, 40, 0, TimeSpan.Zero);

    public static SavedReportResponse Create(
        string? artifactId = null, DateTimeOffset? savedAtUtc = null, DateTimeOffset? outdatedAtUtc = null)
        => new()
        {
            ArtifactId = artifactId ?? ValidArtifactId,
            SavedAtUtc = savedAtUtc ?? ValidSavedAtUtc,
            OutdatedAtUtc = outdatedAtUtc
        };

    public static SavedReportResponse Bogus(int? seed = null)
    {
        var faker = new Bogus.Faker { Random = new Bogus.Randomizer(seed ?? Environment.TickCount) };

        return Create(Ulid.BogusString(faker), ValidSavedAtUtc.AddMinutes(faker.Random.Int(0, 10000)));
    }
}
