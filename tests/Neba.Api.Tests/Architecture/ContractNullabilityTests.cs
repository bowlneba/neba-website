using System.Reflection;
using System.Runtime.CompilerServices;

using Neba.Api.Contracts.SideCuts.ListSideCuts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

[UnitTest]
[Component("Architecture")]
public sealed class ContractNullabilityTests
{
    // The API leaves a null out of its JSON, so the website cannot read a body whose nullable property is required.
    [Fact(DisplayName = "A response property that can be null should not be required")]
    public void Responses_ShouldNotRequireANullableProperty()
    {
        // Arrange
        var nullability = new NullabilityInfoContext();
        var responses = typeof(ListSideCutsResponse).Assembly.GetExportedTypes()
            .Where(type => type.Name.EndsWith("Response", StringComparison.Ordinal));

        // Act
        var offenders = responses
            .SelectMany(type => type.GetProperties())
            .Where(property => property.IsDefined(typeof(RequiredMemberAttribute))
                && nullability.Create(property).ReadState == NullabilityState.Nullable)
            .Select(property => property.DeclaringType!.Name + "." + property.Name)
            .Order(StringComparer.Ordinal);

        // Assert
        offenders.ShouldBeEmpty();
    }
}