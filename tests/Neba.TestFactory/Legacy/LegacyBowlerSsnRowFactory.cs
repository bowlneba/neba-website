using System.Globalization;

using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

internal static class LegacyBowlerSsnRowFactory
{
    public const int ValidId = LegacyBowlerRowFactory.ValidId;
    public const string ValidSsn = LegacySsnSamples.NineDigits;

    public static LegacyBowlerSsnRow Create(int? id = null, string? ssn = null)
        => new(id ?? ValidId, ssn ?? ValidSsn);

    /// <summary>A row whose SSN is blank in the Software; <see cref="Create"/> cannot give one, since null means default.</summary>
    public static LegacyBowlerSsnRow CreateBlank(int? id = null, string? blank = null)
        => new(id ?? ValidId, blank);

    // Ciphertext is not seeded: the legacy format uses a random salt and IV.
    internal static IReadOnlyCollection<LegacyBowlerSsnRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => new LegacyBowlerSsnRow(
            ValidId + i,
            LegacySsnSamples.Encrypt((900_000_000 + (i * 7_919)).ToString(CultureInfo.InvariantCulture))))];
    }

    public static IReadOnlyCollection<LegacyBowlerSsnRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
