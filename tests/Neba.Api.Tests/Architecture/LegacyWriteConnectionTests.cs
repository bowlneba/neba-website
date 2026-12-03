using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Loader;

using Neba.Api.Database;
using Neba.Api.Legacy;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

[UnitTest]
[Component("Architecture")]
public sealed class LegacyWriteConnectionTests
{
    private static readonly ArchUnitNET.Domain.Architecture Architecture =
        new ArchLoader().LoadAssemblies(typeof(AppDbContext).Assembly).Build();

    [Fact(DisplayName = "Only the address send job should be able to open a connection that writes to the Software")]
    public void OnlyTheSendJobAndRegistration_ShouldDependOnTheWriteConnection()
    {
        // Arrange
        var factory = typeof(LegacyWriteConnectionFactory).FullName!;

        // Act: nested and compiler-generated types count as the type that declares them.
        var users = Architecture.Types
            .Where(type => type.Dependencies.Any(dependency => dependency.Target.FullName == factory))
            .Select(type => type.FullName.Split('+')[0])
            .Where(name => name != factory)
            .Distinct()
            .Order()
            .ToList();

        // Assert
        users.ShouldBe(
        [
            typeof(SendBowlerAddressToSoftware).FullName!,
            typeof(LegacyConfiguration).FullName!
        ], ignoreOrder: true);
    }
}
