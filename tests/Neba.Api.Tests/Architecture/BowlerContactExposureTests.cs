using System.Reflection;
using System.Text.RegularExpressions;

using ErrorOr;

using FastEndpoints;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.Api.Features.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;
using Neba.Api.Features.TaxReporting.GetFilingReview;
using Neba.Api.Features.TaxReporting.GetTaxPay;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

/// <summary>
/// A bowler's email and deceased mark never leave the API. A bowler's address leaves it only through the
/// permission-protected staff address contracts listed here. The one named exception: the 1099 earnings list's
/// LeftOutReasons, served only behind Tax.ViewReadiness.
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

    // Exact type and property pairs: a new property is refused until someone adds it here on purpose.
    // The deceased check ignores this list.
    private static readonly HashSet<(Type Type, string Property)> AllowedContactProperties =
    [
        (typeof(BowlerAddressListItemResponse), nameof(BowlerAddressListItemResponse.City)),
        (typeof(BowlerAddressCountsResponse), nameof(BowlerAddressCountsResponse.NoAddress)),
        (typeof(BowlerAddressResponse), nameof(BowlerAddressResponse.Street)),
        (typeof(BowlerAddressResponse), nameof(BowlerAddressResponse.City)),
        (typeof(BowlerAddressResponse), nameof(BowlerAddressResponse.PostalCode)),
        // A request: the address staff send in, behind Bowlers.VerifyAddresses.
        (typeof(SaveBowlerAddressRequest), nameof(SaveBowlerAddressRequest.Address))
    ];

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
                    || (bowlerShaped
                        && (isContactType || ContactName().IsMatch(property.Name))
                        && !AllowedContactProperties.Contains((type, property.Name))))
                {
                    offenders.Add($"{type.FullName}.{property.Name}");
                }

                queue.Enqueue(propertyType);
            }
        }

        return offenders;
    }

    private static IEnumerable<Type> EndpointResponseTypes()
        => EndpointsWithResponses().Select(pair => pair.Response);

    // Whether a type, or anything reachable from its public properties, is one of the allowed contracts.
    private static bool ReachesAllowedContract(Type root)
    {
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>([root]);

        while (queue.TryDequeue(out var type))
        {
            if (!seen.Add(type))
            {
                continue;
            }

            if (AllowedContactProperties.Any(allowed => allowed.Type == type))
            {
                return true;
            }

            foreach (var argument in type.IsGenericType ? type.GetGenericArguments() : [])
            {
                queue.Enqueue(argument);
            }

            if (type.Namespace?.StartsWith("Neba.", StringComparison.Ordinal) == true)
            {
                foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
                {
                    queue.Enqueue(property.PropertyType);
                }
            }
        }

        return false;
    }

    private static IEnumerable<(Type Endpoint, Type Response)> EndpointsWithResponses()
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
                    yield return (type, parent.GetGenericArguments()[1]);
                }
                else if (definition == typeof(EndpointWithoutRequest<>))
                {
                    yield return (type, parent.GetGenericArguments()[0]);
                }
            }
        }
    }

    [Fact(DisplayName = "No contract type should carry a deceased mark, or a bowler's email or address outside the staff address contracts")]
    public void Contracts_ShouldNotExposeBowlerContactOrDeceasedMark()
    {
        // Arrange
        var types = typeof(CollectionResponse<>).Assembly.GetTypes();

        // Act
        var offenders = FindOffenders(types);

        // Assert
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "No endpoint response should carry a deceased mark, or a bowler's email or address outside the staff address contracts")]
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

    [Fact(DisplayName = "Every response that carries a bowler's address should need the Bowlers.ViewAddresses permission")]
    public void AllowedContracts_ShouldBeServedOnlyBehindViewAddresses()
    {
        // Arrange
        BaseEndpoint[] guarded =
        [
            Factory.Create<ListBowlerAddressesEndpoint>(
                new Mock<IQueryHandler<ListBowlerAddressesQuery, PagedResult<BowlerAddressListItemDto>>>(MockBehavior.Strict).Object),
            Factory.Create<GetBowlerAddressCountsEndpoint>(
                new Mock<IQueryHandler<GetBowlerAddressCountsQuery, BowlerAddressCountsDto>>(MockBehavior.Strict).Object),
            Factory.Create<GetBowlerAddressEndpoint>(
                new Mock<IQueryHandler<GetBowlerAddressQuery, ErrorOr<BowlerAddressDto>>>(MockBehavior.Strict).Object)
        ];

        // Act
        var serving = EndpointsWithResponses()
            .Where(pair => ReachesAllowedContract(pair.Response))
            .Select(pair => pair.Endpoint)
            // An endpoint without a request is listed once for each of its two base types.
            .Distinct()
            .ToList();

        // Assert
        serving.ShouldBe(guarded.Select(endpoint => endpoint.GetType()), ignoreOrder: true);

        foreach (var endpoint in guarded)
        {
            endpoint.Definition.PreBuiltUserPolicies.ShouldBe([Permissions.ViewBowlerAddresses.PolicyName]);
        }
    }

    // Whether a type, or anything reachable from its public properties, has a property with this name.
    private static bool ReachesPropertyNamed(Type root, string propertyName)
    {
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>([root]);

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

            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (property.Name == propertyName)
                {
                    return true;
                }

                queue.Enqueue(property.PropertyType);
            }
        }

        return false;
    }

    // The deceased regex does not match "LeftOutReasons", so this test is the only guard on the one named exception.
    [Fact(DisplayName = "Only endpoints that need Tax.ViewReadiness should serve a bowler's left-out reasons")]
    public void LeftOutReasons_ShouldBeServedOnlyBehindViewTaxReadiness()
    {
        // Arrange
        var guarded = Factory.Create<ListYearlyEarningsEndpoint>(
            new Mock<IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>>(MockBehavior.Strict).Object);

        // Act
        var serving = EndpointsWithResponses()
            .Where(pair => ReachesPropertyNamed(pair.Response, nameof(YearlyEarningsListItemResponse.LeftOutReasons)))
            .Select(pair => pair.Endpoint)
            .Distinct()
            .ToList();

        // Assert
        serving.ShouldBe([typeof(GetFilingReviewEndpoint), typeof(ListYearlyEarningsEndpoint)], ignoreOrder: true);
        var review = Factory.Create<GetFilingReviewEndpoint>(
            new Mock<IQueryHandler<GetFilingReviewQuery, FilingReviewDto>>(MockBehavior.Strict).Object);
        review.Definition.PreBuiltUserPolicies.ShouldBe([Permissions.ViewTaxReadiness.PolicyName]);
        guarded.Definition.PreBuiltUserPolicies.ShouldBe([Permissions.ViewTaxReadiness.PolicyName]);
    }

    // Names beside amounts are private financial data.
    [Fact(DisplayName = "Only endpoints that need Tax.ViewReadiness should serve pay amounts")]
    public void PayAmounts_ShouldBeServedOnlyBehindViewTaxReadiness()
    {
        // Arrange
        var guarded = Factory.Create<GetTaxPayEndpoint>(
            new Mock<IQueryHandler<GetTaxPayQuery, TaxPayDto>>(MockBehavior.Strict).Object);

        // Act
        var serving = EndpointsWithResponses()
            .Where(pair => ReachesPropertyNamed(pair.Response, nameof(TaxPayResponse.HasMarkedAmounts)))
            .Select(pair => pair.Endpoint)
            .Distinct()
            .ToList();

        // Assert
        serving.ShouldBe([typeof(GetTaxPayEndpoint)]);
        guarded.Definition.PreBuiltUserPolicies.ShouldBe([Permissions.ViewTaxReadiness.PolicyName]);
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