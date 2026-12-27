using System.Drawing;
using System.Globalization;

using Bogus.DataSets;

using ErrorOr;

using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SideCutFactory
{
    public const int ValidDisplayOrder = 1;
    public const string ValidAbbreviation = "TSC";

    private static void EnsureSuccess(ErrorOr<Success> result)
    {
        if (!result.IsError)
        {
            return;
        }

        throw new InvalidOperationException(result.FirstError.Description);
    }

    public static SideCut Create(
        SideCutId? id = null,
        string? name = null,
        Color? indicator = null,
        LogicalOperator? logicalOperator = null,
        bool active = true,
        IReadOnlyCollection<SideCutCriteriaGroup>? criteriaGroups = null,
        int? displayOrder = null,
        string? abbreviation = null)
    {
        var sideCut = new SideCut
        {
            Id = id ?? SideCutId.New(),
            Name = name ?? "Test Side Cut",
            Abbreviation = abbreviation ?? ValidAbbreviation,
            LogicalOperator = logicalOperator ?? LogicalOperator.And,
            Indicator = indicator ?? Color.Red,
            Active = active,
            DisplayOrder = displayOrder ?? ValidDisplayOrder
        };

        if (criteriaGroups is not null)
        {
            foreach (var criteriaGroup in criteriaGroups.OrderBy(group => group.SortOrder))
            {
                var groupId = sideCut.AddCriteriaGroup(criteriaGroup.LogicalOperator, criteriaGroup.SortOrder).Value;

                foreach (var criterion in criteriaGroup.Criteria)
                {
                    if (criterion.GenderRequirement is not null)
                    {
                        EnsureSuccess(sideCut.AddCriteria(groupId, criterion.GenderRequirement));
                        continue;
                    }

                    EnsureSuccess(sideCut.AddCriteria(groupId, criterion.MinimumAge, criterion.MaximumAge));
                }
            }
        }

        return sideCut;
    }

    public static SideCut Senior()
    {
        var sideCut = new SideCut
        {
            Id = SideCutId.New(),
            Name = "Senior",
            Abbreviation = "SR",
            LogicalOperator = LogicalOperator.And,
            Indicator = Color.Blue,
            Active = true,
            DisplayOrder = 3
        };

        var groupId = sideCut.AddCriteriaGroup(LogicalOperator.And, sortOrder: 1).Value;
        sideCut.AddCriteria(groupId, minimumAge: 50, maximumAge: null);

        return sideCut;
    }

    public static SideCut SuperSenior()
    {
        var sideCut = new SideCut
        {
            Id = SideCutId.New(),
            Name = "Super Senior",
            Abbreviation = "SS",
            LogicalOperator = LogicalOperator.And,
            Indicator = Color.Green,
            Active = true,
            DisplayOrder = 2
        };

        var groupId = sideCut.AddCriteriaGroup(LogicalOperator.And, sortOrder: 1).Value;
        sideCut.AddCriteria(groupId, minimumAge: 60, maximumAge: null);

        return sideCut;
    }

    public static SideCut Women()
    {
        var sideCut = new SideCut
        {
            Id = SideCutId.New(),
            Name = "Women",
            Abbreviation = "W",
            LogicalOperator = LogicalOperator.And,
            Indicator = Color.Pink,
            Active = true,
            DisplayOrder = 1
        };

        var groupId = sideCut.AddCriteriaGroup(LogicalOperator.And, sortOrder: 1).Value;
        sideCut.AddCriteria(groupId, Gender.Female);

        return sideCut;
    }

    public static IReadOnlyCollection<SideCut> StandardNebaSideCuts() =>
        [Senior(), SuperSenior(), Women()];

    public static IReadOnlyCollection<SideCut> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<SideCut>()
            .CustomInstantiator(f =>
            {
                var id = Ulid.BogusString(f);
                var sideCut = new SideCut
                {
                    Id = SideCutId.Parse(id, CultureInfo.InvariantCulture),
                    // Names are unique in the database.
                    Name = $"{f.Lorem.Word()} {id[^6..]}",
                    // Abbreviations are unique too.
                    Abbreviation = id[^3..],
                    DisplayOrder = f.Random.Int(1, 20),
                    Indicator = ColorTranslator.FromHtml(f.Internet.Color(format: ColorFormat.Hex)),
                    LogicalOperator = f.PickRandom(LogicalOperator.And, LogicalOperator.Or),
                    Active = f.Random.Bool()
                };

                var groupCount = f.Random.Int(1, 3);
                var usedSortOrders = new HashSet<int>();

                for (var i = 0; i < groupCount; i++)
                {
                    int sortOrder;
                    do { sortOrder = f.Random.Int(1, 20); } while (!usedSortOrders.Add(sortOrder));

                    var groupId = sideCut.AddCriteriaGroup(
                        f.PickRandom(LogicalOperator.And, LogicalOperator.Or),
                        sortOrder).Value;

                    if (f.Random.Bool())
                    {
                        sideCut.AddCriteria(groupId, f.Random.Int(1, 65), null);
                    }
                    else
                    {
                        sideCut.AddCriteria(groupId, f.PickRandom(Gender.List.ToArray()));
                    }
                }

                return sideCut;
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }

    public static IReadOnlyCollection<SideCut> Bogus(int count, Faker parentFaker)
    {
        ArgumentNullException.ThrowIfNull(parentFaker);
        return Bogus(count, seed: parentFaker.Random.Int());
    }
}