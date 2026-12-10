using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessCheckFactory
{
    public static readonly ReadinessCheckKind ValidKind = ReadinessCheckKind.ResultsNotRecorded;

    public static ReadinessCheck Create(
        ReadinessCheckKind? kind = null,
        string? subjectId = null,
        string? subjectName = null,
        IReadOnlyCollection<ReadinessDetail>? details = null)
        => new()
        {
            Kind = kind ?? ValidKind,
            SubjectId = subjectId,
            SubjectName = subjectName,
            Details = details ?? []
        };

    // Correlation: the year-wide kind (NoThreshold) has no subject or details.
    internal static IReadOnlyCollection<ReadinessCheck> Bogus(int count, Faker faker)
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
                details: hasSubject ? ReadinessDetailFactory.Bogus(faker.Random.Int(0, 2), faker) : []);
        })];
    }

    public static IReadOnlyCollection<ReadinessCheck> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
