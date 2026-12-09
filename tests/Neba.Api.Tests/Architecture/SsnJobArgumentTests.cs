using System.Reflection;

using Neba.Api.Encryption;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.Sync;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

[UnitTest]
[Component("Architecture")]
public sealed class SsnJobArgumentTests
{
    private static readonly Type[] AllowedArgumentTypes = [typeof(int), typeof(bool), typeof(DateTime), typeof(CancellationToken)];

    private static List<string> FindDisallowedParameters(Type jobType)
        => [.. jobType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(method => method.GetParameters().Select(parameter => (method, parameter)))
            .Where(pair => !AllowedArgumentTypes.Contains(pair.parameter.ParameterType))
            .Select(pair => $"{jobType.Name}.{pair.method.Name}({pair.parameter.ParameterType.Name} {pair.parameter.Name})")];

    [Theory(DisplayName = "An SSN job's public methods should take only ids, flags, a date and a cancellation token")]
    [InlineData(typeof(BowlerSsnSyncJob), TestDisplayName = "BowlerSsnSyncJob")]
    [InlineData(typeof(BowlerSsnWeeklySyncJob), TestDisplayName = "BowlerSsnWeeklySyncJob")]
    [InlineData(typeof(BowlerSsnBackfillJob), TestDisplayName = "BowlerSsnBackfillJob")]
    public void SsnJob_ShouldTakeOnlyIdsAndFlags(Type jobType)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(jobType);
        var publicMethods = jobType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);

        // Act
        var offenders = FindDisallowedParameters(jobType);

        // Assert
        publicMethods.ShouldNotBeEmpty();
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "EncryptionSelfCheckJob should carry no property except JobName")]
    public void EncryptionSelfCheckJob_ShouldCarryOnlyJobName()
    {
        // Arrange
        var type = typeof(EncryptionSelfCheckJob);

        // Act
        var names = type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Select(p => p.Name);

        // Assert
        names.ShouldBe(["JobName"]);
    }

    [Fact(DisplayName = "The check should catch a made-up job that takes a string")]
    public void FindDisallowedParameters_ShouldCatchAMadeUpOffender()
    {
        // Arrange
        var type = typeof(MadeUpJob);

        // Act
        var offenders = FindDisallowedParameters(type);

        // Assert
        offenders.ShouldHaveSingleItem().ShouldContain("String ssn");
    }

    internal sealed class MadeUpJob
    {
#pragma warning disable CA1822, IDE0060, RCS1163, S1172 // The check reads instance methods and parameters, as Hangfire jobs have; the body is unused.
        public Task RunAsync(string ssn, CancellationToken ct) => Task.CompletedTask;
#pragma warning restore CA1822, IDE0060, RCS1163, S1172
    }
}