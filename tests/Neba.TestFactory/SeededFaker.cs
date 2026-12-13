namespace Neba.TestFactory;

internal static class SeededFaker
{
    public static Faker Create(int? seed)
    {
        var faker = new Faker();

        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return faker;
    }
}
