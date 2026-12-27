# Verify bowling center addresses

Find a bowling center, see its record, and check its address against the map service.

## Prerequisites

| Permission | Who holds it | What it allows |
| --- | --- | --- |
| `BowlingCenters.ViewCenters` | Admin, Webmaster, Manager, Tournament Director | See the list of centers and each record. |
| `BowlingCenters.VerifyAddress` | Admin, Webmaster, Manager | Check and save a center's address. |

See [`docs/policies/README.md`](../policies/README.md) and [`CanLookUpAddresses`](../policies/can-look-up-addresses.md).

## Find a center

1. Open the Management Portal and click **Bowling Centers**.
2. Search by name, or page through the list. Closed centers are listed too, marked **Closed**.

   ![The list of bowling centers with their city, state and status](images/verify-bowling-center-address/grid.png)

3. Click a name to open its record: the address and its map position, the lanes, and the center's status, certification number, phones, email and website.

   ![A bowling center's record](images/verify-bowling-center-address/record.png)

On a phone, tap a row to see the rest of it.

![The list on a phone with one row open](images/verify-bowling-center-address/phone.png)

## Check and save an address

1. On the record, click **Check address**.
2. Fix any field, then click **Look up**. Centers are in the United States.
3. Pick a match, then click **Save**. **Cancel** closes the form, and asks first if you changed something.

![Possible matches for a center's address](images/verify-bowling-center-address/matches.png)

A center needs a full match: you cannot save a typed address, or a result that matched only part of it. If the lookup is not available, try again in a few minutes.

The public Bowling Centers page then shows the new address. Nothing is sent to the software.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "Someone else saved this center first." | The record was reloaded. Look up again. |
| "The save may or may not have gone through." | Click **Reload** and check the address before you save again. |
| "No matches." | Check the spelling and look up again. |
| "A center needs a full match." | Correct the street, city or ZIP until a result matches all of it. |
| "Bowling center not found." | The record is gone, or the address of the page is wrong. |
| A **Save** button that is grayed out | Look up and choose a match. |
| No **Check address** button | You may view centers but not verify them. |

## Related

- [Management Portal](management-portal.md)
