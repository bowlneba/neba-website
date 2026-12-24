using Bogus;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.UpdateFineTemplate;

namespace Neba.TestFactory.Fines;

public static class UpdateFineTemplateRequestFactory
{
    public const string ValidFineTemplateId = "01MAJNHX00GSTKNDXGQV1KTCZM";
    public const uint ValidVersion = 731;

    public static UpdateFineTemplateRequest Create(
        string? fineTemplateId = null,
        uint? version = null,
        FineTemplateInput? fineTemplate = null,
        bool isRetired = false)
        => new()
        {
            FineTemplateId = fineTemplateId ?? ValidFineTemplateId,
            Version = version ?? ValidVersion,
            FineTemplate = fineTemplate ?? FineTemplateInputFactory.Create(),
            IsRetired = isRetired
        };

    public static IReadOnlyCollection<UpdateFineTemplateRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            fineTemplateId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            version: faker.Random.UInt(1, 1000),
            fineTemplate: FineTemplateInputFactory.Create(name: $"Fine {number}"),
            isRetired: faker.Random.Bool()))];
    }
}
