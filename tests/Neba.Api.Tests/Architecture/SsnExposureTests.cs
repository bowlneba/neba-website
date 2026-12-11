using System.Reflection;
using System.Text.RegularExpressions;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

/// <summary>An SSN, its ciphertext or its hash must never leave the API.</summary>
[UnitTest]
[Component("Architecture")]
public sealed partial class SsnExposureTests
{
    // PascalCase words, so "ClassName" does not match but "Ssn", "SsnHash", "HashOfSsn" and "HasSsnOnFile" do.
    [GeneratedRegex(@"(?:^|(?<=[a-z0-9]))(?:Ssn|SSN|SocialSecurity|TaxId|TaxID)(?=$|[A-Z0-9_])")]
    private static partial Regex SsnName();

    private static readonly Type[] SecretTypeDefinitions = [typeof(Encrypted<>), typeof(Hashed<>), typeof(EncryptedValue<>)];

    // (declaring type, property) pairs allowed to match. Each is a count or a yes/no "SSN on file" answer, never a value.
    private static readonly (Type Type, string Property)[] Allowed =
    [
        (typeof(TaxYearDetailResponse), nameof(TaxYearDetailResponse.AtOrOverWithoutSsnCount)),
        (typeof(YearlyEarningsCountsResponse), nameof(YearlyEarningsCountsResponse.AtOrOverWithoutSsnCount)),
        (typeof(YearlyEarningsListItemResponse), nameof(YearlyEarningsListItemResponse.HasSsnOnFile)),
    ];

    private static bool IsSecretType(Type type)
        => type == typeof(BowlerSsn)
            || (type.IsGenericType && SecretTypeDefinitions.Contains(type.GetGenericTypeDefinition()));

    // The given types and everything reachable from their public properties.
    private static List<string> FindExposures(IEnumerable<Type> roots)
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

            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public))
            {
                var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

                if ((IsSecretType(propertyType) || SsnName().IsMatch(property.Name))
                    && !Allowed.Contains((type, property.Name)))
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

    [Fact(DisplayName = "No contract type should carry an SSN, its ciphertext or its hash")]
    public void Contracts_ShouldNotExposeAnSsn()
    {
        // Arrange
        var types = typeof(CollectionResponse<>).Assembly.GetTypes();

        // Act
        var offenders = FindExposures(types);

        // Assert
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "No endpoint response should carry an SSN, its ciphertext or its hash")]
    public void EndpointResponses_ShouldNotExposeAnSsn()
    {
        // Arrange
        var types = EndpointResponseTypes().ToList();

        // Act
        var offenders = FindExposures(types);

        // Assert
        types.ShouldNotBeEmpty();
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The check should catch an SSN by type or by name however deeply nested, and ignore look-alike names")]
    public void FindExposures_ShouldReportOffenders()
    {
        // Arrange
        Type[] types = [typeof(Outer)];

        // Act
        var offenders = FindExposures(types);

        // Assert
        // "Ssn" twice: Inner.Ssn, and BowlerSsn.Ssn reached through Row.
        offenders.Select(o => o[(o.LastIndexOf('.', StringComparison.Ordinal) + 1)..]).ShouldBe(
            ["Fingerprint", "Sealed", "Cipher", "Row", "Ssn", "Ssn", "SsnHash", "HashOfSsn", "TaxId", "HasSsnOnFile"],
            ignoreOrder: true);
    }

    // Public properties, so the check (which reads public properties) can see them.
    internal sealed class Outer
    {
        public IReadOnlyCollection<Inner> Items { get; init; } = [];
    }

    internal sealed class Inner
    {
        public Hashed<BowlerPii>? Fingerprint { get; init; }

        public EncryptedValue<BowlerPii>? Sealed { get; init; }

        public Encrypted<BowlerPii>? Cipher { get; init; }

        public BowlerSsn? Row { get; init; }

        public string? Ssn { get; init; }

        public string? SsnHash { get; init; }

        public string? HashOfSsn { get; init; }

        public string? TaxId { get; init; }

        public bool HasSsnOnFile { get; init; }

        public string? ClassName { get; init; }
    }
}