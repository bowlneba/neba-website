using System.Globalization;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Encryption;

namespace Neba.TestFactory.Bowlers;

/// <summary>
/// Builds a <see cref="BowlerSsn"/> through <c>BowlerSsn.Create</c>. The hash is real (<see cref="TestBowlerPii"/>), so
/// compare and duplicate tests work. The ciphertext is an opaque stand-in that never holds the SSN: the store and the
/// import never decrypt. A test that must decrypt seals with <see cref="TestBowlerPii.CreateEncryptor"/>.
/// Saving needs a saved bowler's id (foreign key), as with <see cref="Stats.BowlerSeasonStatsFactory"/>.
/// </summary>
internal static class BowlerSsnFactory
{
    public const string ValidCiphertext = "test-ciphertext-not-decryptable";

    public static BowlerSsn Create(BowlerId? bowlerId = null, string? ssn = null, string? ciphertext = null)
        => BowlerSsn.Create(bowlerId ?? BowlerId.New(), CreateValue(ssn, ciphertext));

    public static EncryptedValue<BowlerPii> CreateValue(string? ssn = null, string? ciphertext = null)
        => new(
            new Encrypted<BowlerPii>(ciphertext ?? ValidCiphertext),
            TestBowlerPii.Hash(ssn ?? SsnFactory.ValidSsn));

    internal static IReadOnlyCollection<BowlerSsn> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        // Distinct SSNs, since the hash index is unique; all begin with 9 while i * 7,919 stays under 100,000,000.
        var ssnPool = UniquePool.Create(
            Enumerable.Range(0, Math.Max(count, 1) * 2)
                .Select(i => (900_000_000 + (i * 7_919)).ToString(CultureInfo.InvariantCulture)),
            faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)),
            ssnPool.GetNext()))];
    }

    public static IReadOnlyCollection<BowlerSsn> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
