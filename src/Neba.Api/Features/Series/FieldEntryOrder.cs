namespace Neba.Api.Features.Series;

/// <summary>
/// Orders a Stage's field entries: placed bowlers first by place, then by Bowler of the Year points (high to low),
/// then by name and Bowler id. Shared by the admin and public advancement reads so both show the same order.
/// </summary>
internal static class FieldEntryOrder
{
    extension<T>(IEnumerable<T> entries)
    {
        public IOrderedEnumerable<T> InFieldOrder<TId>(
            Func<T, int?> place,
            Func<T, int?> backfillPoints,
            Func<T, string> lastName,
            Func<T, string> firstName,
            Func<T, TId> bowlerId)
            where TId : IComparable<TId>
        {
            return entries
                .OrderBy(e => place(e) ?? int.MaxValue)
                .ThenByDescending(e => backfillPoints(e) ?? 0)
                .ThenBy(e => lastName(e), StringComparer.OrdinalIgnoreCase)
                .ThenBy(e => firstName(e), StringComparer.OrdinalIgnoreCase)
                .ThenBy(e => bowlerId(e));
        }
    }
}