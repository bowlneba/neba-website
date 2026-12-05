using Bogus;

using Neba.Api.Security.GetUser;

namespace Neba.TestFactory.Security;

public static class UserDetailDtoFactory
{
    public const string ValidEmail = "director@bowlneba.com";
    public const string ValidRole = "Tournament Director";
    public const bool ValidTwoFactorEnabled = false;
    public const string ValidVersion = "8a2c1f4e-5b7d-4c0a-9e31-6f2b8d4a7c19";

    internal static UserDetailDto Create(
        Ulid? userId = null,
        string? email = null,
        bool? emailConfirmed = null,
        IReadOnlyCollection<string>? roles = null,
        IReadOnlyCollection<string>? addedPermissions = null,
        IReadOnlyCollection<string>? removedPermissions = null,
        string? version = null,
        bool? twoFactorEnabled = null)
        => new()
        {
            UserId = userId ?? Ulid.NewUlid(),
            Email = email ?? ValidEmail,
            EmailConfirmed = emailConfirmed ?? true,
            Roles = roles ?? [ValidRole],
            AddedPermissions = addedPermissions ?? ["Sponsors.CreateSponsor"],
            RemovedPermissions = removedPermissions ?? ["Tournaments.DeleteTournament"],
            Version = version ?? ValidVersion,
            TwoFactorEnabled = twoFactorEnabled ?? ValidTwoFactorEnabled
        };

    internal static IReadOnlyCollection<UserDetailDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new UserDetailDto
        {
            UserId = Ulid.Bogus(faker),
            Email = faker.Internet.Email(),
            EmailConfirmed = faker.Random.Bool(),
            Roles = [faker.Random.Word()],
            AddedPermissions = [],
            RemovedPermissions = [],
            Version = faker.Random.Guid().ToString(),
            TwoFactorEnabled = faker.Random.Bool()
        })];
    }

    internal static IReadOnlyCollection<UserDetailDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}