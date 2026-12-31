using Microsoft.AspNetCore.Components;

namespace Neba.Website.Server.Tournaments.Portal.PrizeList;

/// <summary>The field to focus after the next render. The section that holds it takes it.</summary>
public sealed class PrizeListFocus
{
    /// <summary>The field's ID, or null.</summary>
    public string? Pending { get; set; }

    /// <summary>Focuses the pending field when the section holds it.</summary>
    public async Task TakeAsync(IReadOnlyDictionary<string, ElementReference> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        if (Pending is { } id && fields.TryGetValue(id, out var field))
        {
            Pending = null;
            await field.FocusAsync();
        }
    }
}
