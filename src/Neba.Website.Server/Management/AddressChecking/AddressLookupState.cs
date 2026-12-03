using ErrorOr;

using Humanizer;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;

namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>How far a lookup got.</summary>
public enum AddressLookupStatus
{
    /// <summary>No lookup yet.</summary>
    NotRun,
    /// <summary>Waiting for the answer.</summary>
    Running,
    /// <summary>The map service answered.</summary>
    Completed,
    /// <summary>The map service could not answer.</summary>
    Unavailable,
    /// <summary>The API refused the input.</summary>
    Rejected,
}

/// <summary>Where one lookup stands. A new instance means a new answer, so a form drops its choice.</summary>
public sealed record AddressLookupState
{
    /// <summary>How far the lookup got.</summary>
    public required AddressLookupStatus Status { get; init; }

    /// <summary>The matches, when completed.</summary>
    public IReadOnlyCollection<AddressMatchResponse> Matches { get; init; } = [];

    /// <summary>The API's reason, when <see cref="Status"/> is Rejected.</summary>
    public string? Message { get; init; }

    /// <summary>No lookup yet.</summary>
    public static AddressLookupState NotRun { get; } = new() { Status = AddressLookupStatus.NotRun };

    /// <summary>A lookup in progress.</summary>
    public static AddressLookupState Running { get; } = new() { Status = AddressLookupStatus.Running };

    /// <summary>Text for the polite live region.</summary>
    public string Announcement
    {
        get
        {
            if (Status != AddressLookupStatus.Completed)
            {
                return string.Empty;
            }

            return Matches.Count == 0
                ? "No matches"
                : "possible match".ToQuantity(Matches.Count, formatProvider: DisplayCulture.English);
        }
    }

    /// <summary>The state an answer leaves.</summary>
    public static AddressLookupState From(ErrorOr<LookUpAddressResponse> result)
    {
        if (result.IsError)
        {
            return result.FirstError.Type == ErrorType.Validation
                ? new() { Status = AddressLookupStatus.Rejected, Message = result.FirstError.Description }
                : new() { Status = AddressLookupStatus.Unavailable };
        }

        return result.Value.IsAvailable
            ? new() { Status = AddressLookupStatus.Completed, Matches = result.Value.Matches }
            : new() { Status = AddressLookupStatus.Unavailable };
    }
}
