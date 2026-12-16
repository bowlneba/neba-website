using System.Reflection;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Legacy;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

// Reflection over constructors, not ArchUnit: reflection tells IEncryptor<BowlerPii> apart from IEncryptor<AuthenticatorSecrets>.
[UnitTest]
[Component("Architecture")]
public sealed class SsnSecretAccessTests
{
    private static readonly Type[] BowlerPiiSecrets =
    [
        typeof(IEncryptor<BowlerPii>), typeof(IHasher<BowlerPii>), typeof(Encryptor<BowlerPii>), typeof(Hasher<BowlerPii>)
    ];

    private static List<string> FindTakers(IEnumerable<Type> types, IReadOnlyCollection<Type> secrets)
        => [.. types
            .Where(type => !type.IsGenericTypeDefinition
                && type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .SelectMany(constructor => constructor.GetParameters())
                    .Any(parameter => secrets.Contains(parameter.ParameterType)))
            .Select(Outermost)
            .Select(type => type.FullName!)
            .Distinct()
            .Order()];

    private static Type Outermost(Type type)
    {
        while (type.DeclaringType is not null)
        {
            type = type.DeclaringType;
        }

        return type;
    }

    [Fact(DisplayName = "Only the SSN import, the TIN checks, 1099 filing and the encryption self-check should take the BowlerPii encryptor or hasher")]
    public void OnlyNamedClasses_ShouldTakeBowlerPiiSecrets()
    {
        // Arrange
        var types = typeof(AppDbContext).Assembly.GetTypes();

        // Act
        var takers = FindTakers(types, BowlerPiiSecrets);

        // Assert
        takers.ShouldBe(
            [
                typeof(LegacyBowlerSsnImport).FullName!,
                typeof(EncryptionSelfCheckJobHandler).FullName!,
                typeof(TaxBanditsTinMatcher).FullName!,
                typeof(TaxBanditsReturnFiler).FullName!,
                typeof(Neba.Api.Features.TaxReporting.TinProfiles).FullName!,
                typeof(Neba.Api.Features.TaxReporting.TinCheckSubmitter).FullName!,
                typeof(Neba.Api.Features.TaxReporting.ChangeLegalName.ChangeLegalNameCommandHandler).FullName!,
            ],
            ignoreOrder: true);
    }

    [Fact(DisplayName = "Only the SSN import should take the legacy decryptor")]
    public void OnlyTheImport_ShouldTakeLegacyDecryptor()
    {
        // Arrange
        var types = typeof(AppDbContext).Assembly.GetTypes();

        // Act
        var takers = FindTakers(types, [typeof(LegacyDecryptor)]);

        // Assert
        takers.ShouldBe([typeof(LegacyBowlerSsnImport).FullName!]);
    }

    [Fact(DisplayName = "The check should find a made-up class that takes the BowlerPii encryptor, even in a nested type")]
    public void FindTakers_ShouldCatchAMadeUpOffender()
    {
        // Arrange
        Type[] types = [typeof(MadeUpOffender.Nested)];

        // Act
        var takers = FindTakers(types, BowlerPiiSecrets);

        // Assert
        takers.ShouldBe([typeof(SsnSecretAccessTests).FullName!]);
    }

    [Fact(DisplayName = "The check should not flag a class that takes another key's encryptor")]
    public void FindTakers_ShouldIgnoreOtherKeys()
    {
        // Arrange
        Type[] types = [typeof(OtherKeyUser)];

        // Act
        var takers = FindTakers(types, BowlerPiiSecrets);

        // Assert
        takers.ShouldBeEmpty();
    }

    internal static class MadeUpOffender
    {
        internal sealed class Nested(IEncryptor<BowlerPii> encryptor)
        {
            public IEncryptor<BowlerPii> Encryptor { get; } = encryptor;
        }
    }

    internal sealed class OtherKeyUser(IEncryptor<AuthenticatorSecrets> encryptor)
    {
        public IEncryptor<AuthenticatorSecrets> Encryptor { get; } = encryptor;
    }
}