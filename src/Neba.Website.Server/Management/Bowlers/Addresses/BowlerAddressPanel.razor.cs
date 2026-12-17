using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.Website.Server.Management.Bowlers.Addresses;

/// <summary>One bowler's address and the work on it. Key it by load, so each load starts clean.</summary>
public sealed partial class BowlerAddressPanel : ComponentBase, IDisposable
{
    private AddressFormModel _loaded = default!;
    private AddressFormModel _model = default!;
    private EditContext _editContext = default!;
    private ValidationMessageStore _messages = default!;
    private AddressLookupState? _seenLookup;
    private AddressEditState _reported;
    private ElementReference _heading;
    private string? _selectedToken;
    private bool _keepTyped;
    private bool _cannotBeVerified;
    private bool _warnUnit;

    /// <summary>Replaces the bowler's name as the heading, on a page already titled with it.</summary>
    [Parameter] public string? Heading { get; set; }
    /// <summary>The bowler as loaded.</summary>
    [Parameter, EditorRequired] public BowlerAddressResponse Bowler { get; set; } = default!;
    /// <summary>Whether the person may change the address.</summary>
    [Parameter, EditorRequired] public bool CanVerify { get; set; }
    /// <summary>Where the lookup stands.</summary>
    [Parameter, EditorRequired] public AddressLookupState Lookup { get; set; } = AddressLookupState.NotRun;
    /// <summary>Null until loaded.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<RegionOption>? UsStates { get; set; }
    /// <summary>Null until loaded.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<RegionOption>? CanadianProvinces { get; set; }
    /// <summary>The state or province lists did not load.</summary>
    [Parameter] public bool RegionsFailed { get; set; }
    /// <summary>The send status time in the person's own time zone.</summary>
    [Parameter] public DateTimeOffset? SendStatusLocalTime { get; set; }
    /// <summary>Why the last save or send did not finish.</summary>
    [Parameter] public AddressNotice? Notice { get; set; }
    /// <summary>A save is running.</summary>
    [Parameter] public bool IsSaving { get; set; }
    /// <summary>A resend is running.</summary>
    [Parameter] public bool IsResending { get; set; }

    /// <summary>Moves focus, and so the phone's scroll, to the heading on first render.</summary>
    [Parameter] public bool FocusHeading { get; set; }

    /// <summary>Look up what was typed.</summary>
    [Parameter, EditorRequired] public EventCallback<LookUpAddressRequest> OnLookUp { get; set; }
    /// <summary>The lookup no longer fits the fields.</summary>
    [Parameter, EditorRequired] public EventCallback OnLookupCleared { get; set; }
    /// <summary>Save the choice.</summary>
    [Parameter, EditorRequired] public EventCallback<SaveBowlerAddressInput> OnSave { get; set; }
    /// <summary>Move to the next bowler. Without it there is no Skip button.</summary>
    [Parameter] public EventCallback OnSkip { get; set; }
    /// <summary>Send the address to the software again.</summary>
    [Parameter, EditorRequired] public EventCallback OnResend { get; set; }
    /// <summary>Load the bowler again.</summary>
    [Parameter, EditorRequired] public EventCallback OnReload { get; set; }
    /// <summary>Load the state and province lists again.</summary>
    [Parameter, EditorRequired] public EventCallback OnRetryRegions { get; set; }
    /// <summary>What a navigation would now lose.</summary>
    [Parameter, EditorRequired] public EventCallback<AddressEditState> OnEditStateChanged { get; set; }

    // A save or resend ends in a load that replaces the form, so typing now would be lost.
    private bool IsLocked => IsSaving || IsResending;
    private bool IsLookingUp => Lookup.Status == AddressLookupStatus.Running;
    private bool HasRun => Lookup.Status is AddressLookupStatus.Completed or AddressLookupStatus.Unavailable;
    private bool HasChoice => _keepTyped || _selectedToken is not null;
    private bool IsVerifiedUnchanged => Bowler.Latitude is not null && _model.HasSameAddressText(_loaded);

    // A resend reloads the bowler, which would drop whatever the form holds, a picked choice included.
    private string? ResendBlockedReason
        => _reported == AddressEditState.Clean ? null : "Save your changes before trying again.";

    private bool OffersCannotBeVerified
        => Lookup.Status == AddressLookupStatus.Completed && _keepTyped && !IsVerifiedUnchanged;

    private string? UnitWarningText
        => _warnUnit
            ? "The street you typed names a unit that this match leaves out. Put it in Unit if it belongs to the address."
            : null;

    private string StatusText
        => Bowler switch
        {
            { Latitude: not null } => "Verified",
            _ when string.IsNullOrWhiteSpace(Bowler.Street) => "No address",
            { CannotBeVerified: true } => "Can't be verified",
            _ => "Not verified",
        };

    private string? StatusClass
        => StatusText switch
        {
            "Verified" => "mgmt-pill-good",
            "Not verified" => "mgmt-pill-warn",
            _ => null,
        };

    private (string Class, string Text, string? Advice)? SendFailure
        => Bowler.SoftwareSendStatus switch
        {
            "Failed" => ("mgmt-note-bad", FailedText, null),
            "Pending" when Bowler.IsNotSent => ("mgmt-note-bad", "The send did not run.", null),
            "TooLong" => ("mgmt-note-warn", "Street and unit, or city, is too long for the software.",
                "Shorten them and save again, or fix it in the software."),
            "ChangedInSoftware" => ("mgmt-note-warn", "The address there changed first.",
                "If the next sync does not bring it here, fix it in the software."),
            _ => null,
        };

    private string FailedText
        => SendStatusLocalTime is { } at
            ? "Sending failed. It was last tried on " + at.ToString("MMM d, yyyy", DisplayCulture.English)
                + " at " + at.ToString("h:mm tt", DisplayCulture.English) + "."
            : "Sending failed.";

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _loaded = AddressFormModel.From(Bowler);
        _model = _loaded.Copy();
        _editContext = new EditContext(_model);
        _messages = new ValidationMessageStore(_editContext);
        _editContext.OnFieldChanged += HandleFieldChanged;
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (!ReferenceEquals(Lookup, _seenLookup))
        {
            _seenLookup = Lookup;
            _selectedToken = null;
            _keepTyped = false;
            _cannotBeVerified = false;
            _warnUnit = false;
            await NotifyEditStateAsync();
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && FocusHeading)
        {
            await _heading.FocusAsync();
        }
    }

    private static string OrNone(string? value) => string.IsNullOrWhiteSpace(value) ? "None" : value;

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs args)
    {
        _messages.Clear(args.FieldIdentifier);
        _editContext.NotifyValidationStateChanged();
    }

    private bool Show(IReadOnlyList<AddressFieldError> errors)
    {
        _messages.Clear();

        foreach (var error in errors)
        {
            _messages.Add(_editContext.Field(error.FieldName), error.Message);
        }

        _editContext.NotifyValidationStateChanged();
        return errors.Count == 0;
    }

    private Task LookUpAsync()
        => !IsLookingUp && Show(_model.ValidateForLookUp())
            ? OnLookUp.InvokeAsync(_model.ToLookUpRequest())
            : Task.CompletedTask;

    private async Task LookupFieldChangedAsync()
    {
        if (Lookup.Status != AddressLookupStatus.NotRun)
        {
            await OnLookupCleared.InvokeAsync();
        }

        await NotifyEditStateAsync();
    }

    private Task PickMatchAsync(AddressMatchResponse match)
    {
        _selectedToken = match.MatchToken;
        _keepTyped = false;
        _cannotBeVerified = false;
        _warnUnit = UnitMarkers.IsMissingFromMatch(_model.Street, match.Street);
        return NotifyEditStateAsync();
    }

    private Task PickTypedAsync()
    {
        _selectedToken = null;
        _keepTyped = true;
        _cannotBeVerified = Bowler.CannotBeVerified;
        _warnUnit = false;
        return NotifyEditStateAsync();
    }

    private Task SaveAsync()
    {
        if (IsSaving || !HasChoice || (_keepTyped && !Show(_model.ValidateForKeepTyped())))
        {
            return Task.CompletedTask;
        }

        // Without the checkbox, an unchanged address keeps its mark.
        var cannotBeVerified = OffersCannotBeVerified
            ? _cannotBeVerified
            : Bowler.CannotBeVerified && _model.HasSameAddressText(_loaded);

        return OnSave.InvokeAsync(new SaveBowlerAddressInput
        {
            Version = Bowler.Version,
            Unit = _model.UnitOrNull,
            MatchToken = _keepTyped ? null : _selectedToken,
            Typed = _keepTyped ? _model.ToTypedInput() : null,
            CannotBeVerified = _keepTyped && cannotBeVerified,
        });
    }

    private Task NotifyEditStateAsync()
    {
        var state = AddressEditState.Clean;

        if (!_model.Matches(_loaded))
        {
            state = AddressEditState.TextEdited;
        }
        else if (HasChoice)
        {
            state = AddressEditState.ChoiceOnly;
        }

        if (state == _reported)
        {
            return Task.CompletedTask;
        }

        _reported = state;
        return OnEditStateChanged.InvokeAsync(state);
    }

    /// <inheritdoc />
    public void Dispose() => _editContext.OnFieldChanged -= HandleFieldChanged;
}