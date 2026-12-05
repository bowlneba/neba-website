using Bogus;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;

namespace Neba.TestFactory.Security;

public static class SignInWithTwoFactorRequestFactory
{
    public const string ValidUserId = LoginResponseFactory.ValidUserId;
    public const string ValidChallenge = LoginResponseFactory.ValidTwoFactorChallenge;
    public const string ValidCode = "123456";
    public const bool ValidIsRecoveryCode = false;

    public static SignInWithTwoFactorRequest Create(
        string? userId = null,
        string? challenge = null,
        string? code = null,
        bool? isRecoveryCode = null)
        => new()
        {
            SignIn = new SignInWithTwoFactorInput
            {
                UserId = userId ?? ValidUserId,
                Challenge = challenge ?? ValidChallenge,
                Code = code ?? ValidCode,
                IsRecoveryCode = isRecoveryCode ?? ValidIsRecoveryCode,
            }
        };

    internal static IReadOnlyCollection<SignInWithTwoFactorRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new SignInWithTwoFactorRequest
        {
            SignIn = new SignInWithTwoFactorInput
            {
                UserId = Ulid.BogusString(faker),
                Challenge = faker.Random.AlphaNumeric(128),
                Code = faker.Random.ReplaceNumbers("######"),
                IsRecoveryCode = faker.Random.Bool(),
            }
        })];
    }

    public static IReadOnlyCollection<SignInWithTwoFactorRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}