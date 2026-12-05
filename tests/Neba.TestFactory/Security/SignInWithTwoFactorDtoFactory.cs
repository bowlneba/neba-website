using Bogus;

using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

namespace Neba.TestFactory.Security;

public static class SignInWithTwoFactorDtoFactory
{
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    internal static SignInWithTwoFactorDto Create(
        TokenPair? tokens = null,
        Ulid? userId = null,
        string? email = null)
        => new()
        {
            Tokens = tokens ?? TokenPairFactory.Create(),
            UserId = userId ?? Ulid.NewUlid(),
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<SignInWithTwoFactorDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new SignInWithTwoFactorDto
        {
            Tokens = TokenPairFactory.Bogus(1, faker).Single(),
            UserId = Ulid.Bogus(faker),
            Email = faker.Internet.Email(),
        })];
    }

    internal static IReadOnlyCollection<SignInWithTwoFactorDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}