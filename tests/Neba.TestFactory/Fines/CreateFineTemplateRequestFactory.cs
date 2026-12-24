using Bogus;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.CreateFineTemplate;

namespace Neba.TestFactory.Fines;

public static class CreateFineTemplateRequestFactory
{

    public static CreateFineTemplateRequest Create(
        FineTemplateInput? fineTemplate = null)
        => new()
        {
            FineTemplate = fineTemplate ?? FineTemplateInputFactory.Create()
        };

    public static IReadOnlyCollection<CreateFineTemplateRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            fineTemplate: FineTemplateInputFactory.Create(name: $"Fine {number}")))];
    }
}
