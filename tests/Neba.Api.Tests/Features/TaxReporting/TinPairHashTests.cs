using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class TinPairHashTests
{
    private static TinFingerprint Compute(Name name, string digits = SsnFactory.ValidSsn)
        => TinPairHash.Compute(TestBowlerPii.CreateHasher(), name, TestBowlerPii.Hash(digits));

    [Fact(DisplayName = "Case, outer spaces and composed accents should give one hash")]
    public void Compute_ShouldIgnoreCaseSpacesAndComposition()
    {
        // Arrange
        var composed = NameFactory.Create("José", "McDonald");
        var decomposed = NameFactory.Create(" JOSÉ ", "mcdonald");

        // Act
        var first = Compute(composed);
        var second = Compute(decomposed);

        // Assert
        second.ShouldBe(first);
    }

    [Fact(DisplayName = "Each legal name part should change the pair hash and leave the SSN hash")]
    public void Compute_ShouldChangeWithEachNamePart()
    {
        // Arrange
        var name = NameFactory.Create("David", "Smith", "Lee");
        Name[] changed =
        [
            name with { FirstName = "Dave" },
            name with { MiddleName = "Ray" },
            name with { MiddleName = null },
            name with { LastName = "Smyth" },
            name with { Suffix = NameSuffix.Jr },
        ];
        var original = Compute(name);

        // Act
        var hashes = changed.Select(candidate => Compute(candidate)).ToList();

        // Assert
        hashes.Select(hash => hash.PairHash).ShouldNotContain(original.PairHash);
        hashes.Select(hash => hash.PairHash).ShouldBeUnique();
        hashes.ShouldAllBe(hash => hash.SsnHash == original.SsnHash);
    }

    [Fact(DisplayName = "A new SSN should change both hashes")]
    public void Compute_ShouldChangeBoth_WhenSsnChanges()
    {
        // Arrange
        var name = NameFactory.Create();
        var original = Compute(name);

        // Act
        var changed = Compute(name, "900654321");

        // Assert
        changed.PairHash.ShouldNotBe(original.PairHash);
        changed.SsnHash.ShouldNotBe(original.SsnHash);
    }

    [Fact(DisplayName = "A nickname should not count")]
    public void Compute_ShouldIgnoreNickname()
    {
        // Arrange
        var name = NameFactory.Create();

        // Act
        var first = Compute(name);
        var second = Compute(name with { Nickname = "Ace" });

        // Assert
        second.ShouldBe(first);
    }

    [Fact(DisplayName = "Letters should not move between name parts")]
    public void Compute_ShouldKeepPartsApart()
    {
        // Arrange & Act
        var first = Compute(NameFactory.Create("AB", "C"));
        var second = Compute(NameFactory.Create("A", "BC"));

        // Assert
        second.PairHash.ShouldNotBe(first.PairHash);
    }
}
