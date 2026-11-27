using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

public static class SeriesPositionFactory
{
    public const int ValidPosition = 1;

    /// <summary>Position 1, bowled, in a Series with no Finale.</summary>
    public static SeriesPosition Create(
        BowlerId? bowlerId = null,
        int? position = null,
        bool bowled = true,
        bool? isFinalist = null,
        int? computedPosition = null,
        int? finalePosition = null)
    {
        // Build as computed, then move, as a replacement does.
        var place = position ?? ValidPosition;
        var computed = computedPosition ?? place;
        var result = SeriesPosition.Create(bowlerId ?? BowlerId.New(), computed, bowled, isFinalist);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Failed to create series position: {result.Errors[0].Description}");
        }

        if (place != computed)
        {
            if (place <= 0 || isFinalist is not { } finalist)
            {
                throw new InvalidOperationException("A moved position needs a positive position and a finalist flag.");
            }

            result.Value.TakePlace(place, finalist);
        }

        if (finalePosition is not null)
        {
            if (finalePosition <= 0 || isFinalist != true)
            {
                throw new InvalidOperationException("Only a finalist has a positive finale position.");
            }

            result.Value.SetFinalePosition(finalePosition);
        }

        return result.Value;
    }

    /// <summary>Positions 1..count, each a new bowler who bowled.</summary>
    public static IReadOnlyCollection<SeriesPosition> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(1, count).Select(position => Create(
            new BowlerId(Ulid.BogusString(faker)),
            position))];
    }
}
