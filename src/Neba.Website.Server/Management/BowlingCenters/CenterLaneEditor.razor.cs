using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>The form that replaces a center's lane ranges.</summary>
public sealed partial class CenterLaneEditor : ComponentBase
{
    private readonly Dictionary<LaneRangeRow, string> _rowErrors = [];
    private List<LaneRangeRow> _rows = [];
    private List<(int?, int?, string)> _initial = [];
    private LaneTotals _saved;
    private LaneRangeRow? _focusRow;
    private bool _focusEnd;
    private ElementReference _addButton;
    private bool _focusAdd;
    private bool _isDirty;
    private LaneNotice? _focusedNotice;
    private ElementReference _noticeBox;

    private LaneNotice? HiddenNotice { get; set; }

    // An old server message must not sit beside the form's own messages.
    private LaneNotice? Shown => ReferenceEquals(Notice, HiddenNotice) ? null : Notice;

    /// <summary>The center whose lanes are edited.</summary>
    [Parameter, EditorRequired] public BowlingCenterRecordResponse Center { get; set; } = default!;
    /// <summary>Why the last save did not go through.</summary>
    [Parameter] public LaneNotice? Notice { get; set; }
    /// <summary>Whether a save is in flight.</summary>
    [Parameter] public bool IsSaving { get; set; }
    /// <summary>Whether a reload is in flight.</summary>
    [Parameter] public bool IsReloading { get; set; }
    /// <summary>Saves the ranges.</summary>
    [Parameter, EditorRequired] public EventCallback<SaveBowlingCenterLanesInput> OnSave { get; set; }
    /// <summary>Asks to close the form.</summary>
    [Parameter, EditorRequired] public EventCallback OnCancel { get; set; }
    /// <summary>Reloads the center after a save of unknown outcome.</summary>
    [Parameter, EditorRequired] public EventCallback OnReload { get; set; }
    /// <summary>Reports whether the rows differ from the stored ones.</summary>
    [Parameter, EditorRequired] public EventCallback<bool> OnDirtyChanged { get; set; }

    private bool IsBusy => IsSaving || IsReloading;

    private LaneTotals Current => LaneTotals.From(_rows.Select(row => (row.StartLane, row.EndLane)));

    /// <inheritdoc />
    // The page recreates the form (@key) after a reload, so reading the record once is enough.
    protected override void OnInitialized()
    {
        _rows = [.. Center.LaneRanges.Select(LaneRangeRow.From)];
        _saved = LaneTotals.From(_rows.Select(row => (row.StartLane, row.EndLane)));

        if (_rows.Count == 0)
        {
            _rows.Add(new LaneRangeRow());
        }

        _initial = [.. _rows.Select(row => row.Values)];
        _focusRow = _rows[0];
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // A server refusal shows above the rows, out of sight of Save on a phone.
        if (!IsSaving && Shown is { } notice && !ReferenceEquals(notice, _focusedNotice))
        {
            _focusedNotice = notice;
            _focusRow = null;
            await _noticeBox.FocusAsync();
        }
        else if (_focusRow is { } row)
        {
            var input = _focusEnd ? row.EndInput : row.StartInput;
            _focusRow = null;
            _focusEnd = false;
            await input.FocusAsync();
        }
        else if (_focusAdd)
        {
            _focusAdd = false;
            await _addButton.FocusAsync();
        }
    }

    private Task ChangedAsync(LaneRangeRow row)
    {
        _rowErrors.Remove(row);
        return NotifyDirtyAsync();
    }

    private Task AddAsync()
    {
        var row = new LaneRangeRow();
        _rows.Add(row);
        _focusRow = row;
        return NotifyDirtyAsync();
    }

    private Task RemoveAsync(LaneRangeRow row)
    {
        _rows.Remove(row);
        _rowErrors.Clear(); // Messages name rows by number, which just changed.
        _focusAdd = true;
        return NotifyDirtyAsync();
    }

    private Task NotifyDirtyAsync()
    {
        var isDirty = !_rows.Select(row => row.Values).SequenceEqual(_initial);

        if (isDirty == _isDirty)
        {
            return Task.CompletedTask;
        }

        _isDirty = isDirty;
        return OnDirtyChanged.InvokeAsync(isDirty);
    }

    private static bool IsUsable(int? lane) => lane is >= 1 and <= LaneLimits.MaxLaneNumber;

    // Only that each number is there and in range. The API checks the lane rules.
    private static string? Check(int number, LaneRangeRow row)
        => row switch
        {
            { StartLane: null } or { EndLane: null } => $"Range {number}: enter both lane numbers.",
            { StartLane: < 1 or > LaneLimits.MaxLaneNumber } or { EndLane: < 1 or > LaneLimits.MaxLaneNumber }
                => $"Range {number}: lane numbers must be from 1 to {LaneLimits.MaxLaneNumber}.",
            _ => null
        };

    private Task SaveAsync()
    {
        if (IsBusy)
        {
            return Task.CompletedTask;
        }

        _rowErrors.Clear();
        HiddenNotice = Notice;

        foreach (var (index, row) in _rows.Index())
        {
            if (Check(index + 1, row) is { } message)
            {
                _rowErrors[row] = message;
            }
        }

        if (_rowErrors.Count > 0)
        {
            _focusRow = _rows.First(_rowErrors.ContainsKey);
            _focusEnd = IsUsable(_focusRow.StartLane);
            return Task.CompletedTask;
        }

        return OnSave.InvokeAsync(new SaveBowlingCenterLanesInput
        {
            Version = Center.Version,
            Ranges = [.. _rows.Select(row => new LaneRangeInput
            {
                StartLane = row.StartLane!.Value,
                EndLane = row.EndLane!.Value,
                PinFallType = row.PinFall
            })]
        });
    }
}