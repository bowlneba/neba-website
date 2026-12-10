using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessCheckDtoFactory
{
    public static readonly ReadinessCheckKind ValidKind = ReadinessCheckKind.ResultsNotRecorded;

    // kind takes the domain type; Kind, IsWarning and Message come from it, as the handler maps them.
    public static ReadinessCheckDto Create(
        ReadinessCheckKind? kind = null,
        string? subjectId = null,
        string? subjectName = null,
        IReadOnlyCollection<ReadinessDetailDto>? details = null)
    {
        var resolved = kind ?? ValidKind;

        return new()
        {
            Kind = resolved.Name,
            IsWarning = resolved.IsWarning,
            Message = resolved.Message,
            SubjectId = subjectId,
            SubjectName = subjectName,
            Details = details ?? []
        };
    }

    // Correlation: the year-wide kind (NoThreshold) has no subject or details.
    internal static IReadOnlyCollection<ReadinessCheckDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var kind = faker.PickRandom(ReadinessCheckKind.List.ToArray());
            var hasSubject = kind != ReadinessCheckKind.NoThreshold;

            return Create(
                kind: kind,
                subjectId: hasSubject ? Ulid.BogusString(faker) : null,
                subjectName: hasSubject ? faker.Random.Words(2) : null,
                details: hasSubject ? ReadinessDetailDtoFactory.Bogus(faker.Random.Int(0, 2), faker) : []);
        })];
    }

    public static IReadOnlyCollection<ReadinessCheckDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
