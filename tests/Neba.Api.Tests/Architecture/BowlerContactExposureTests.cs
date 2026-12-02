using System.Reflection;
using System.Text.RegularExpressions;

using FastEndpoints;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts;
using Neba.Api.Database;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

/// <summary>
/// A bowler's address, email and deceased mark never leave the API.
/// </summary>
[UnitTest]
[Component("Architecture")]
public sealed partial class BowlerContactExposureTests
{
    [GeneratedRegex("deceased", RegexOptions.IgnoreCase)]
    private static partial Regex DeceasedName();

    [GeneratedRegex("address|email|street|city|postal|zip", RegexOptions.IgnoreCase)]
    private static partial Regex ContactName();

    // One bowler's data: the type's name says Bowler, or it carries a BowlerId.
    private static bool IsBowlerShaped(Type type)
        => type.Name.Contains("Bowler", StringComparison.OrdinalIgnoreCase)
            || type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Any(property => property.Name == "BowlerId");

    // The given types and everything reachable from their public properties.
    private static List<string> FindOffenders(IEnumerable<Type> roots)
    {
        var offenders = new List<string>();
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>(roots);

        while (queue.TryDequeue(out var type))
        {
            if (!seen.Add(type))
            {
                continue;
            }

            foreach (var argument in type.IsGenericType ? type.GetGenericArguments() : [])
            {
                queue.Enqueue(argument);
            }

            if (type.IsArray)
            {
                queue.Enqueue(type.GetElementType()!);
            }

            if (type.Namespace?.StartsWith("Neba.", StringComparison.Ordinal) != true)
            {
                continue;
            }

            var bowlerShaped = IsBowlerShaped(type);

            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public))
            {
                var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                var isContactType = propertyType == typeof(Address) || propertyType == typeof(EmailAddress);

                if (DeceasedName().IsMatch(property.Name)
                    || (bowlerShaped && (isContactType || ContactName().IsMatch(property.Name))))
                {
                    offenders.Add($"{type.FullName}.{property.Name}");
                }

                queue.Enqueue(propertyType);
            }
        }

        return offenders;
    }

    private static IEnumerable<Type> EndpointResponseTypes()
    {
        foreach (var type in typeof(AppDbContext).Assembly.GetTypes().Where(t => !t.IsAbstract))
        {
            for (var parent = type.BaseType; parent is not null; parent = parent.BaseType)
            {
                if (!parent.IsGenericType)
                {
                    continue;
                }

                var definition = parent.GetGenericTypeDefinition();
                if (definition == typeof(Endpoint<,>))
                {
                    yield return parent.GetGenericArguments()[1];
                }
                else if (definition == typeof(EndpointWithoutRequest<>))
                {
                    yield return parent.GetGenericArguments()[0];
                }
            }
        }
    }

    [Fact(DisplayName = "No contract type should carry a deceased mark, or a bowler's address or email")]
    public void Contracts_ShouldNotExposeBowlerContactOrDeceasedMark()
    {
        // Arrange
        var types = typeof(CollectionResponse<>).Assembly.GetTypes();

        // Act
        var offenders = FindOffenders(types);

        // Assert
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "No endpoint response should carry a deceased mark, or a bowler's address or email")]
    public void EndpointResponses_ShouldNotExposeBowlerContactOrDeceasedMark()
    {
        // Arrange
        var types = EndpointResponseTypes().ToList();

        // Act
        var offenders = FindOffenders(types);

        // Assert
        types.ShouldNotBeEmpty();
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The check should catch a deceased mark anywhere and bowler contact data by type or name, but not another type's address")]
    public void FindOffenders_ShouldReportOffenders()
    {
        // Arrange
        Type[] types = [typeof(Outer)];

        // Act
        var offenders = FindOffenders(types);

        // Assert
        offenders.Count.ShouldBe(4);
        offenders.ShouldContain(o => o.EndsWith("+Outer.IsDeceased", StringComparison.Ordinal));
        offenders.ShouldContain(o => o.EndsWith("+FinalistRow.Email", StringComparison.Ordinal));
        offenders.ShouldContain(o => o.EndsWith("+FakeBowlerSummary.Home", StringComparison.Ordinal));
        offenders.ShouldContain(o => o.EndsWith("+FakeBowlerSummary.City", StringComparison.Ordinal));
    }

    // Properties here are public so the check, which reads public properties, can see them.
    internal sealed class Outer
    {
        public IReadOnlyCollection<FinalistRow> Rows { get; init; } = [];

        public FakeBowlerSummary? Bowler { get; init; }

        public CenterSummary? Center { get; init; }

        public bool IsDeceased { get; init; }
    }

    internal sealed class FinalistRow
    {
        public string BowlerId { get; init; } = string.Empty;

        public string? Email { get; init; }
    }

    internal sealed class FakeBowlerSummary
    {
        public string Name { get; init; } = string.Empty;

        public Address? Home { get; init; }

        public string? City { get; init; }
    }

    // Not bowler-shaped: a center's street and email are allowed.
    internal sealed class CenterSummary
    {
        public string Street { get; init; } = string.Empty;

        public string? EmailAddress { get; init; }
    }
}
