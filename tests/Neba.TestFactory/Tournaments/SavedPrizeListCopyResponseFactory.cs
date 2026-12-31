using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class SavedPrizeListCopyResponseFactory
{
    public const string ValidArtifactId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public static readonly DateTimeOffset ValidMadeAtUtc = new(2027, 7, 11, 22, 40, 0, TimeSpan.Zero);

    public static SavedPrizeListCopyResponse Create(bool isOutOfDate = false)
        => new() { ArtifactId = ValidArtifactId, MadeAtUtc = ValidMadeAtUtc, IsOutOfDate = isOutOfDate };
}
