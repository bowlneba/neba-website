using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Bowlers.Fines;

namespace Neba.Website.Tests.Management.Bowlers.Fines;

[UnitTest]
[Component("Website.Management.Fines")]
public sealed class FinesModuleTests
{
    [Fact(DisplayName = "The page policy and the sidebar permission should be the same one")]
    public void Policy_ShouldMatchThePermission()
    {
        // Arrange

        // Act
        var module = FinesModule.Module;

        // Assert
        FinesModule.Policy.ShouldBe(Permissions.ViewFines.PolicyName);
        module.Permission.ShouldBe(Permissions.ViewFines);
        module.Owns(FinesModule.ListRoute).ShouldBeTrue();
        FinesModule.UnpaidHref.ShouldBe("/management/fines?status=Unpaid");
    }
}
