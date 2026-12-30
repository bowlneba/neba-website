using Neba.Api.Features.Tournaments.SaveFinalsReport;

namespace Neba.TestFactory.Tournaments;

public static class SaveFinalsReportDtoFactory
{
    public const string ValidArtifactId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public static readonly DateTimeOffset ValidSavedAtUtc = new(2027, 7, 11, 22, 40, 0, TimeSpan.Zero);

    internal static SavedFinalsReportDto Create(
        string? artifactId = null, DateTimeOffset? savedAtUtc = null, DateTimeOffset? outdatedAtUtc = null)
        => new()
        {
            ArtifactId = artifactId ?? ValidArtifactId,
            SavedAtUtc = savedAtUtc ?? ValidSavedAtUtc,
            OutdatedAtUtc = outdatedAtUtc
        };
}
