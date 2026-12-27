using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>One editable lane range.</summary>
internal sealed class LaneRangeRow
{
    // The record returns names and the save takes values.
    public const string FreeFall = "FF";
    public const string StringPin = "SP";

    public int? StartLane { get; set; }

    public int? EndLane { get; set; }

    public string PinFall { get; set; } = FreeFall;

    public ElementReference StartInput { get; set; }

    public ElementReference EndInput { get; set; }

    public (int?, int?, string) Values => (StartLane, EndLane, PinFall);

    public static LaneRangeRow From(BowlingCenterRecordLaneRangeResponse range)
        => new()
        {
            StartLane = range.StartLane,
            EndLane = range.EndLane,
            PinFall = range.PinFallType switch
            {
                "Free Fall" => FreeFall,
                "String Pin" => StringPin,
                // A type this form does not know stays unchosen: the API refuses it rather than change it.
                _ => string.Empty
            }
        };
}