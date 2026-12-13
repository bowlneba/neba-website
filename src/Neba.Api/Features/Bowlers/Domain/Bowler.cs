
using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Stats.Domain;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// Represents a bowler in the NEBA system. This is an aggregate root entity that encapsulates all information and behavior related to a bowler.
/// </summary>
/// <remarks>
/// The bowler owns its memberships (see <see cref="AddMembership"/>). Addresses are verified by staff on the website or
/// come from the organization management software through the <c>/legacy</c> sync; a verified US address is sent back
/// to it. Email and the deceased mark come from the software. A deceased bowler stays in history but is left out of
/// searches and pickers.
/// </remarks>
public sealed class Bowler
    : AggregateRoot
{
    /// <summary>A send to the software still pending after this long counts as not sent.</summary>
    public static readonly TimeSpan PendingSendCutoff = TimeSpan.FromHours(1);

    /// <summary>
    /// Gets the unique identifier for the bowler.
    /// </summary>
    public required BowlerId Id { get; init; }

    /// <summary>
    /// Gets the bowler's full name (value object containing first name, last name, middle name, suffix, and optional nickname).
    /// </summary>
    public Name Name { get; internal set; } = null!;

    /// <summary>
    /// Gets the legacy identifier from the existing NEBA website database (used for data migration; maintained for historical reference).
    /// </summary>
    public int? WebsiteId { get; init; }

    /// <summary>
    /// Gets the legacy identifier from the existing organization management software (used for data migration; maintained for historical reference).
    /// </summary>
    public int? LegacyId { get; init; }

    /// <summary>
    /// Gets the bowler's gender (used for agent-specific side cut criteria; will be populated during data migration from the organization management software).
    /// </summary>
    public Gender? Gender { get; internal set; }

    /// <summary>
    /// Gets the bowler's date of birth (used for age-based side cut criteria; will be populated during data migration from the organization management software).
    /// </summary>
    [PersonalData]
    public DateOnly? DateOfBirth { get; internal set; }

    /// <summary>
    /// Gets the bowler's USBC membership ID; null until known.
    /// </summary>
    public string? UsbcId { get; internal set; }

    /// <summary>Gets the bowler's mailing address; null until known. Verified when it has coordinates.</summary>
    [PersonalData]
    public Address? Address { get; private set; }

    /// <summary>Gets the bowler's email address; null until known.</summary>
    [PersonalData]
    public EmailAddress? EmailAddress { get; private set; }

    /// <summary>Gets whether the bowler is deceased. Set once by <see cref="MarkDeceased"/>; never cleared.</summary>
    [PrivateData]
    public bool IsDeceased { get; private set; }

    /// <summary>Gets the last address text synced from the organization management software, normalized. Sync use only; removed at Software sunset.</summary>
    [PersonalData]
    public string? LegacyAddressText { get; private set; }

    /// <summary>Gets whether staff marked the unverified address as one the map service cannot verify.</summary>
    public bool AddressCannotBeVerified { get; private set; }

    /// <summary>Gets the state of an outstanding send of the address to the software; null when nothing is outstanding.</summary>
    public SoftwareAddressStatus? SoftwareAddressStatus { get; private set; }

    /// <summary>Gets when <see cref="SoftwareAddressStatus"/> was set; null when it is null.</summary>
    public DateTimeOffset? SoftwareAddressStatusAt { get; private set; }

    /// <summary>Gets the normalized software address text the last write-back replaced; empty when it was blank. Removed at Software sunset.</summary>
    [PersonalData]
    public string? SoftwarePreviousAddressText { get; private set; }

    /// <summary>Gets the row version used to refuse a save based on an old read. Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144:Unused private types or members should be removed", Justification = "EF writes the database's row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170:Use read-only auto-implemented property", Justification = "EF writes the database's row version through the setter.")]
    public uint Version { get; private set; }

    /// <summary>Whether a send with this status counts as not sent.</summary>
    public static bool IsNotSentToSoftware(SoftwareAddressStatus? status, DateTimeOffset? statusAt, DateTimeOffset now)
        => status is not null
            && (status != Domain.SoftwareAddressStatus.Pending || statusAt < now - PendingSendCutoff);

    /// <summary>Whether staff may send again: a failed send, or one pending past <see cref="PendingSendCutoff"/>.</summary>
    public static bool IsSoftwareSendRetryable(SoftwareAddressStatus? status, DateTimeOffset? statusAt, DateTimeOffset now)
        => status == Domain.SoftwareAddressStatus.Failed
            || (status == Domain.SoftwareAddressStatus.Pending && statusAt < now - PendingSendCutoff);

    /// <summary>
    /// Marks the bowler deceased: clears the email, keeps only the address's region and country (no coordinates),
    /// clears the synced address text and everything about verification and sending. Does nothing when already marked.
    /// </summary>
    public void MarkDeceased()
    {
        if (IsDeceased)
        {
            return;
        }

        IsDeceased = true;
        EmailAddress = null;
        Address = Address?.ToRegionOnly();
        LegacyAddressText = null;
        AddressCannotBeVerified = false;
        SoftwarePreviousAddressText = null;
        ClearSoftwareAddressStatus();
    }

    /// <summary>
    /// Sets the mailing address and clears the cannot-be-verified mark and any outstanding send. A deceased bowler
    /// keeps only its region and country.
    /// </summary>
    internal void ChangeAddress(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        Address = IsDeceased ? address.ToRegionOnly() : address;
        AddressCannotBeVerified = false;
        ClearSoftwareAddressStatus();
    }

    /// <summary>Saves a map match. A US address of a bowler the software knows is queued to be sent to it.</summary>
    internal ErrorOr<Success> VerifyAddress(Address address, bool writeBackAvailable, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (IsDeceased)
        {
            return BowlerErrors.NotFound(Id);
        }

        if (address.Coordinates is null)
        {
            return BowlerErrors.AddressCoordinatesRequired;
        }

        ChangeAddress(address);

        if (writeBackAvailable && address.Country == Country.UnitedStates && LegacyId is not null)
        {
            QueueSoftwareSend(now);
        }

        return Result.Success;
    }

    /// <summary>
    /// Saves an address as typed, without coordinates. The same text as the verified address changes nothing.
    /// </summary>
    internal ErrorOr<Success> KeepTypedAddress(Address address, bool cannotBeVerified)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (IsDeceased)
        {
            return BowlerErrors.NotFound(Id);
        }

        if (Address?.Coordinates is not null && Address.HasSameText(address))
        {
            return cannotBeVerified ? BowlerErrors.CannotBeVerifiedHasCoordinates : Result.Success;
        }

        if (cannotBeVerified && string.IsNullOrWhiteSpace(address.Street))
        {
            return AddressErrors.StreetIsRequired;
        }

        ChangeAddress(address with { Coordinates = null });
        AddressCannotBeVerified = cannotBeVerified;

        return Result.Success;
    }

    /// <summary>Queues a failed or stale send again.</summary>
    internal ErrorOr<Success> RetrySoftwareSend(bool writeBackAvailable, DateTimeOffset now)
    {
        if (IsDeceased)
        {
            return BowlerErrors.NotFound(Id);
        }

        if (!writeBackAvailable
            || LegacyId is null
            || Address is not { Coordinates: not null }
            || Address.Country != Country.UnitedStates
            || !IsSoftwareSendRetryable(SoftwareAddressStatus, SoftwareAddressStatusAt, now))
        {
            return BowlerErrors.AddressSendNotRetryable;
        }

        QueueSoftwareSend(now);

        return Result.Success;
    }

    /// <summary>
    /// Records the text written to the software and the text it replaced, null when the software already held it. The
    /// status is cleared only when what was written is still the website's address; otherwise a newer send owns it.
    /// </summary>
    internal void RecordSoftwareAddressWritten(string writtenText, string? replacedText, bool stillCurrent)
    {
        ArgumentNullException.ThrowIfNull(writtenText);

        if (IsDeceased)
        {
            return;
        }

        // With nothing seen to be replaced, the last synced text is the best guess.
        var replaced = replacedText ?? LegacyAddressText ?? string.Empty;

        // Only when different, so a repeated run cannot overwrite the real previous text.
        if (!string.Equals(replaced, writtenText, StringComparison.Ordinal))
        {
            SoftwarePreviousAddressText = replaced;
        }

        LegacyAddressText = writtenText;

        if (stillCurrent)
        {
            ClearSoftwareAddressStatus();
        }
    }

    /// <summary>Records that the send failed for good.</summary>
    internal void MarkSoftwareSendFailed(DateTimeOffset now)
        => SetSoftwareAddressStatus(Domain.SoftwareAddressStatus.Failed, now);

    /// <summary>Records that the address does not fit the software's columns.</summary>
    internal void MarkSoftwareSendTooLong(DateTimeOffset now)
        => SetSoftwareAddressStatus(Domain.SoftwareAddressStatus.TooLong, now);

    /// <summary>Records that the software's address is no longer the one last synced.</summary>
    internal void MarkSoftwareSendChangedInSoftware(DateTimeOffset now)
        => SetSoftwareAddressStatus(Domain.SoftwareAddressStatus.ChangedInSoftware, now);

    /// <summary>Clears any outstanding send.</summary>
    internal void ClearSoftwareAddressStatus()
    {
        SoftwareAddressStatus = null;
        SoftwareAddressStatusAt = null;
    }

    /// <summary>Forgets the replaced software text, once it has been reported as returned.</summary>
    internal void ClearSoftwarePreviousAddressText()
        => SoftwarePreviousAddressText = null;

    /// <summary>Sets the email address. Does nothing for a deceased bowler.</summary>
    internal void ChangeEmailAddress(EmailAddress emailAddress)
    {
        ArgumentNullException.ThrowIfNull(emailAddress);

        if (!IsDeceased)
        {
            EmailAddress = emailAddress;
        }
    }

    /// <summary>Saves the synced address text. Does nothing for a deceased bowler.</summary>
    internal void ChangeLegacyAddressText(string? text)
    {
        if (!IsDeceased)
        {
            LegacyAddressText = text;
        }
    }

    /// <summary>Replaces the legal name, keeping the nickname. False when nothing changed.</summary>
    internal bool ChangeLegalName(Name legalName)
    {
        ArgumentNullException.ThrowIfNull(legalName);

        var updated = legalName with { Nickname = Name.Nickname };

        if (updated == Name)
        {
            return false;
        }

        Name = updated;

        return true;
    }

    private readonly List<BowlerSeasonStats> _seasonStats = [];
    internal IReadOnlyCollection<BowlerSeasonStats> SeasonStats
        => _seasonStats.AsReadOnly();

    private readonly List<BowlerMembership> _memberships = [];

    /// <summary>
    /// The bowler's memberships, past and current. Must be loaded before calling <see cref="AddMembership"/>:
    /// the eligibility rules read this collection, and an unloaded one would let every purchase pass.
    /// </summary>
    internal IReadOnlyCollection<BowlerMembership> Memberships
        => _memberships.AsReadOnly();

    /// <summary>
    /// Adds a membership of <paramref name="type"/> starting on <paramref name="startDate"/>, or returns
    /// the first eligibility rule the bowler's existing memberships break.
    /// </summary>
    /// <param name="type">The membership type to buy.</param>
    /// <param name="startDate">The first day of the membership, derived from <see cref="TimeProvider"/> by the caller.</param>
    public ErrorOr<Success> AddMembership(MembershipType type, DateOnly startDate)
    {
        var membership = BowlerMembership.Create(
            type,
            startDate,
            [.. _memberships.Select(held => held.ToSnapshot())]);

        if (membership.IsError)
        {
            return membership.Errors;
        }

        _memberships.Add(membership.Value);

        return Result.Success;
    }

    /// <summary>
    /// Adds a membership copied from the organization management software exactly as stored. Runs no eligibility
    /// rules. For the legacy migration and feed only; skip legacy <c>System Import</c> records before calling.
    /// </summary>
    /// <param name="legacyId">The membership's identifier in the legacy database.</param>
    /// <param name="type">The membership type, resolved with <c>MembershipType.FromLegacyId</c>.</param>
    /// <param name="cost">The cost as stored.</param>
    /// <param name="startDate">The start date as stored.</param>
    /// <param name="endDate">The end date as stored.</param>
    internal ErrorOr<Success> AddLegacyMembership(
        int legacyId,
        MembershipType type,
        decimal cost,
        DateOnly startDate,
        DateOnly endDate)
    {
        if (_memberships.Any(held => held.LegacyId == legacyId))
        {
            return BowlerMembershipErrors.LegacyIdAlreadyAdded(legacyId);
        }

        var membership = BowlerMembership.CreateFromLegacy(legacyId, type, cost, startDate, endDate);

        if (membership.IsError)
        {
            return membership.Errors;
        }

        _memberships.Add(membership.Value);

        return Result.Success;
    }

    private void QueueSoftwareSend(DateTimeOffset now)
    {
        SetSoftwareAddressStatus(Domain.SoftwareAddressStatus.Pending, now);
        AddDomainEvent(new BowlerAddressSendRequested { BowlerId = Id });
    }

    private void SetSoftwareAddressStatus(SoftwareAddressStatus status, DateTimeOffset now)
    {
        if (IsDeceased)
        {
            return;
        }

        SoftwareAddressStatus = status;
        SoftwareAddressStatusAt = now;
    }
}