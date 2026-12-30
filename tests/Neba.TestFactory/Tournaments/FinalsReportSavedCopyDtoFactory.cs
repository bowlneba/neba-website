using Neba.Api.Features.Tournaments.ListFinalsReports;

namespace Neba.TestFactory.Tournaments;

public static class FinalsReportSavedCopyDtoFactory
{
    public const string ValidArtifactId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public static readonly DateTimeOffset ValidSavedAtUtc = new(2027, 7, 11, 22, 40, 0, TimeSpan.Zero);

    internal static SavedFinalsReportDto Create(
        string? artifactId = null, DateTimeOffset? savedAtUtc = null, DateTimeOffset? outdatedAtUtc = null)
        => new(artifactId ?? ValidArtifactId, savedAtUtc ?? ValidSavedAtUtc, outdatedAtUtc);

    internal static IReadOnlyCollection<SavedFinalsReportDto> Bogus(int count, int? seed = null)
    {
        var faker = new Bogus.Faker { Random = new Bogus.Randomizer(seed ?? Environment.TickCount) };

        return [.. Enumerable.Range(0, count).Select(_ => Create(Ulid.BogusString(faker)))];
    }
}