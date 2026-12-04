using Neba.Api.Contacts.Domain;
using Neba.Api.ReferenceData.ListCanadianProvinces;

namespace Neba.TestFactory.ReferenceData;

public static class CanadianProvinceDtoFactory
{
    public static CanadianProvinceDto Create(
        string? name = null,
        string? code = null)
        => new()
        {
            Name = name ?? CanadianProvince.Ontario.Name,
            Code = code ?? CanadianProvince.Ontario.Value
        };

    public static IReadOnlyCollection<CanadianProvinceDto> CreateAll()
        => [.. CanadianProvince.List.Select(province => new CanadianProvinceDto { Name = province.Name, Code = province.Value })];

    internal static IReadOnlyCollection<CanadianProvinceDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count)
            .Select(_ => faker.PickRandom(CanadianProvince.List.ToArray()))
            .Select(province => Create(province.Name, province.Value))];
    }

    public static IReadOnlyCollection<CanadianProvinceDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}