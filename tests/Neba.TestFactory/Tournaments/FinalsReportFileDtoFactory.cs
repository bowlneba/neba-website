using System.Text;

using Neba.Api.Features.Tournaments.PrintFinalsReport;

namespace Neba.TestFactory.Tournaments;

public static class FinalsReportFileDtoFactory
{
    public const string ValidFileName = "cut-sheet-2027-07-10.pdf";

    internal static FinalsReportFileDto Create(byte[]? content = null, string? fileName = null)
        => new(content ?? Encoding.ASCII.GetBytes("%PDF-1.7"), fileName ?? ValidFileName);

    internal static FinalsReportFileDto Bogus(int? seed = null)
    {
        var faker = new Bogus.Faker { Random = new Bogus.Randomizer(seed ?? Environment.TickCount) };

        return Create(faker.Random.Bytes(32), faker.Random.AlphaNumeric(12) + ".pdf");
    }
}
