using Bogus;

using Neba.Api.Contracts.Security;
using Neba.Api.Security.Domain;

namespace Neba.TestFactory.Security;

public static class StoredRefreshTokenFactory
{
    public const string ValidHash = "hashed-refresh-token-value";
    public static readonly DateTimeOffset ValidIssuedAt = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public static readonly IReadOnlyList<string> ValidAuthenticationMethods = AuthenticationMethods.PasswordOnly;

    public static StoredRefreshToken Create(
        string? hash = null,
        DateTimeOffset? issuedAt = null,
        IReadOnlyList<TokenSlot>? extraSlots = null,
        IReadOnlyList<string>? authenticationMethods = null,
        DateTimeOffset? twoFactorCodeAcceptedAt = null)
        => new()
        {
            Slots = [.. new[] { new TokenSlot { Hash = hash ?? ValidHash, GracedUntil = null } }, .. extraSlots ?? []],
            IssuedAt = issuedAt ?? ValidIssuedAt,
            AuthenticationMethods = authenticationMethods ?? ValidAuthenticationMethods,
            TwoFactorCodeAcceptedAt = twoFactorCodeAcceptedAt,
        };

    internal static IReadOnlyCollection<StoredRefreshToken> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var issuedAt = faker.Date.PastOffset(2);
            var twoFactor = faker.Random.Bool();

            return new StoredRefreshToken
            {
                Slots = [new TokenSlot { Hash = faker.Random.Hash(), GracedUntil = null }],
                IssuedAt = issuedAt,
                AuthenticationMethods = twoFactor ? AuthenticationMethods.TwoFactor : AuthenticationMethods.PasswordOnly,
                TwoFactorCodeAcceptedAt = twoFactor ? issuedAt : null,
            };
        })];
    }

    public static IReadOnlyCollection<StoredRefreshToken> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}