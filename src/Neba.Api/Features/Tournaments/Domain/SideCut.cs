using System.Drawing;

using ErrorOr;

using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// A named, reusable eligibility predicate that identifies a subgroup of bowlers who qualify
/// for an alternative advancement path in a tournament round. A Side Cut has its own Cut Line,
/// evaluated independently of the Main Cut.
/// </summary>
public sealed class SideCut
    : AggregateRoot
{
    /// <summary>
    /// The unique identifier for this Side Cut.
    /// </summary>
    public required SideCutId Id { get; init; }

    /// <summary>
    /// The display name of this Side Cut (e.g., "Senior", "Women").
    /// </summary>
    public required string Name { get; init; }

    /// <summary>The letters shown beside a bowler in this side cut, such as SS.</summary>
    public required string Abbreviation { get; init; }

    /// <summary>
    /// Where this Side Cut comes in a list. A lower value comes first.
    /// </summary>
    public required int DisplayOrder { get; init; }

    /// <summary>
    /// The Display Color assigned to this Side Cut, used to visually distinguish qualifying
    /// entries in tournament management interfaces.
    /// </summary>
    public required Color Indicator { get; init; }

    /// <summary>
    /// The Group Composition Operator — the logical operator applied at the Side Cut level to combine
    /// the Boolean results of its Criterion Groups (e.g., <c>And</c> requires all groups to match;
    /// <c>Or</c> requires at least one to match).
    /// </summary>
    public required LogicalOperator LogicalOperator { get; init; }

    /// <summary>
    /// Whether this Side Cut is active and available for use in tournament configuration.
    /// </summary>
    public required bool Active { get; init; }

    private readonly List<SideCutCriteriaGroup> _criteriaGroups = [];

    /// <summary>
    /// The collection of criteria groups associated with this Side Cut.
    /// </summary>
    public IReadOnlyCollection<SideCutCriteriaGroup> CriteriaGroups
        => _criteriaGroups.AsReadOnly();

    /// <summary>True or false, or null when the bowler's record lacks what is needed to tell.</summary>
    public bool? Matches(Gender? gender, DateOnly? dateOfBirth, DateOnly onDate)
        => Combine(LogicalOperator, _criteriaGroups.Select(group =>
            Combine(group.LogicalOperator, group.Criteria.Select(c => c.Matches(gender, dateOfBirth, onDate)))));

    // A method on purpose: EF would map a property of this type as a second navigation.
    internal IEnumerable<SideCutCriteria> AllCriteria() => _criteriaGroups.SelectMany(group => group.Criteria);

    private static bool? Combine(LogicalOperator logicalOperator, IEnumerable<bool?> results)
    {
        var all = results.ToList();
        if (all.Count == 0)
        {
            return false;
        }

        // And is settled by one false, Or by one true. Otherwise one unknown leaves it unknown.
        var settles = logicalOperator != LogicalOperator.And;
        bool? unsettled = all.Contains(null) ? null : !settles;
        return all.Contains(settles) ? settles : unsettled;
    }

    /// <summary>
    /// Adds a new criteria group to this Side Cut with the given logical operator and sort order.
    /// Returns the new group's ID so callers can subsequently add criteria to it.
    /// Sort order must be unique among all groups on this Side Cut.
    /// </summary>
    public ErrorOr<SideCutCriteriaGroupId> AddCriteriaGroup(LogicalOperator logicalOperator, int sortOrder)
    {
        if (_criteriaGroups.Any(g => g.SortOrder == sortOrder))
        {
            return SideCutErrors.DuplicateSortOrder(sortOrder);
        }

        var groupResult = SideCutCriteriaGroup.Create(this, logicalOperator, sortOrder);
        if (groupResult.IsError)
        {
            return groupResult.Errors;
        }

        _criteriaGroups.Add(groupResult.Value);

        return groupResult.Value.Id;
    }

    /// <summary>
    /// Adds or replaces the age requirement on the identified criteria group.
    /// </summary>
    public ErrorOr<Success> AddCriteria(SideCutCriteriaGroupId groupId, int? minimumAge, int? maximumAge)
    {
        var group = _criteriaGroups.SingleOrDefault(g => g.Id.Equals(groupId));

        return group is null
            ? SideCutErrors.CriteriaGroupNotFound(groupId)
            : group.AddCriteria(minimumAge, maximumAge);
    }

    /// <summary>
    /// Adds or replaces the gender requirement on the identified criteria group.
    /// </summary>
    public ErrorOr<Success> AddCriteria(SideCutCriteriaGroupId groupId, Gender gender)
    {
        var group = _criteriaGroups.SingleOrDefault(g => g.Id.Equals(groupId));

        return group is null
            ? SideCutErrors.CriteriaGroupNotFound(groupId)
            : group.AddCriteria(gender);
    }
}

internal static class SideCutErrors
{
    public static Error DuplicateSortOrder(int sortOrder)
        => Error.Conflict(
            code: "SideCut.DuplicateSortOrder",
            description: $"A criteria group with sort order {sortOrder} already exists on this Side Cut.",
            metadata: new Dictionary<string, object> { { "sortOrder", sortOrder } });

    public static Error CriteriaGroupNotFound(SideCutCriteriaGroupId groupId)
        => Error.NotFound(
            code: "SideCut.CriteriaGroupNotFound",
            description: $"No criteria group with ID {groupId} exists on this Side Cut.",
            metadata: new Dictionary<string, object> { { "groupId", groupId.Value.ToString() } });
}