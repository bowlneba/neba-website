using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contacts.Domain;
using Neba.Api.Domain;

namespace Neba.Api.Features.BowlingCenters.Domain;

/// <summary>
/// Represents a bowling center.
/// </summary>
public sealed class BowlingCenter
    : AggregateRoot
{
    /// <summary>
    /// The certification number of the bowling center.
    /// </summary>
    public CertificationNumber CertificationNumber { get; init; } = null!;

    /// <summary>
    /// The name of the bowling center.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The status of the bowling center.
    /// </summary>
    public BowlingCenterStatus Status { get; init; } = BowlingCenterStatus.Open;

    /// <summary>
    /// The address of the bowling center. Change it only through <see cref="VerifyAddress"/>.
    /// </summary>
    [SuppressMessage("Design", "S2292:Trivial properties should be auto-implemented", Justification = "VerifyAddress writes the field, so the property can stay init-only.")]
    [SuppressMessage("Roslynator", "RCS1085:Use auto-implemented property", Justification = "VerifyAddress writes the field, so the property can stay init-only.")]
    public Address Address
    {
        get => _address;
        init => _address = value;
    }

    private Address _address = Address.Empty;

    /// <summary>
    /// The phone numbers of the bowling center.
    /// </summary>
    // Must stay `new List<PhoneNumber>()`, NOT the `[]` collection-expression form: target-typed to
    // the interface property type, `[]` resolves to a fixed-size T[] at runtime, which throws
    // NotSupportedException when EF's owned-collection fixup tries to Add into it while
    // materializing a BowlingCenter with phone numbers. See CLAUDE.md "EF Core Navigation Fixup".
    // Guarded by BowlingCenterTests.PhoneNumbers_DefaultInstance_ShouldSupportAdd_ForEfFixup.
    [SuppressMessage("Style", "IDE0305:Simplify collection initialization", Justification = "See preceding comment — [] would regress to a fixed-size array.")]
    [SuppressMessage("Style", "IDE0028:Simplify collection initialization", Justification = "See preceding comment — [] would regress to a fixed-size array.")]
    public IReadOnlyCollection<PhoneNumber> PhoneNumbers { get; init; } = new List<PhoneNumber>();

    /// <summary>
    /// The email address of the bowling center.
    /// </summary>
    public EmailAddress? EmailAddress { get; init; }

    /// <summary>
    /// The website of the bowling center.
    /// </summary>
    public string? Website { get; init; }

    /// <summary>
    /// The lane configuration of the bowling center. Change it only through <see cref="ReconfigureLanes"/>.
    /// </summary>
    [SuppressMessage("Design", "S2292:Trivial properties should be auto-implemented", Justification = "ReconfigureLanes writes the field, so the property can stay init-only.")]
    [SuppressMessage("Roslynator", "RCS1085:Use auto-implemented property", Justification = "ReconfigureLanes writes the field, so the property can stay init-only.")]
    public LaneConfiguration Lanes
    {
        get => _lanes;
        init => _lanes = value;
    }

    private LaneConfiguration _lanes = null!;

    /// <summary>
    /// The website ID of the bowling center.
    /// </summary>
    public int? WebsiteId { get; init; }

    /// <summary>
    /// The legacy ID of the bowling center.
    /// </summary>
    public int? LegacyId { get; init; }

    /// <summary>Gets the row version used to refuse a save based on an old read. Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "EF writes the database's row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170:Use read-only auto-implemented property", Justification = "EF writes the database's row version through the setter.")]
    public uint Version { get; private set; }

    /// <summary>Replaces the address with a US map match. A center must always have coordinates.</summary>
    internal ErrorOr<Success> VerifyAddress(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.Country != Country.UnitedStates)
        {
            return BowlingCenterErrors.AddressMustBeInUnitedStates;
        }

        if (address.Coordinates is null)
        {
            return BowlingCenterErrors.AddressCoordinatesRequired;
        }

        _address = address;

        return Result.Success;
    }

    /// <summary>Replaces every lane range. An equal set leaves the current one in place.</summary>
    internal ErrorOr<Success> ReconfigureLanes(IReadOnlyCollection<LaneRange> ranges)
    {
        var configuration = LaneConfiguration.Create(ranges);

        if (configuration.IsError)
        {
            return configuration.Errors;
        }

        // A center with no range rows may load with no LaneConfiguration at all.
        if (_lanes is not null
            && configuration.Value.Ranges.SequenceEqual(_lanes.Ranges.OrderBy(range => range.StartLane)))
        {
            return Result.Success;
        }

        _lanes = configuration.Value;

        return Result.Success;
    }
}
