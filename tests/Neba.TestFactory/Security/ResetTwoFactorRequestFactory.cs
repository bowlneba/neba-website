using Bogus;

using Neba.Api.Contracts.Security.ResetTwoFactor;

namespace Neba.TestFactory.Security;

public static class ResetTwoFactorRequestFactory
{
    public const string ValidUserId = LoginResponseFactory.ValidUserId;

    public static ResetTwoFactorRequest Create(
        string? userId = null)
        => new()
        {
            UserId = userId ?? ValidUserId,
        };

    internal static IReadOnlyCollection<ResetTwoFactorRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ResetTwoFactorRequest
        {
            UserId = Ulid.BogusString(faker),
        })];
    }

    public static IReadOnlyCollection<ResetTwoFactorRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}