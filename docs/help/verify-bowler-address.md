# Verify bowler addresses

Check a bowler's mailing address against the map service, fix it, and save it. A saved US address is also sent to the software.

## Prerequisites

| Permission | Who holds it | What it allows |
| --- | --- | --- |
| `Bowlers.ViewAddresses` | Admin, Webmaster, Manager, Tournament Director | See the list and each bowler's address. |
| `Bowlers.VerifyAddresses` | Admin, Webmaster, Manager, Tournament Director | Look up, save, skip, and try a failed send again. |

See [`docs/policies/README.md`](../policies/README.md) and [`CanLookUpAddresses`](../policies/can-look-up-addresses.md).

## Find a bowler

1. Open the Management Portal and click **Addresses** under **Bowlers**. Home's lines, such as "12 bowler addresses are not verified", open this page too.
2. The list starts on **Unverified** and opens its first bowler. Use **Show** to pick another list, or search by name.

![The list of bowlers beside the open bowler's address](images/verify-bowler-address/list-and-bowler.png)

| List | Who is in it |
| --- | --- |
| Unverified | Has a street address that no one has verified. |
| No address | Has no street address. |
| Can't be verified | Marked as an address the map service cannot confirm. |
| Not sent to the software | A saved address that did not reach the software. |
| Verified | Verified against the map service. |
| All | Every bowler. |

## Check and save an address

1. Fix any field, then click **Look up** (or press Enter).
2. Pick a match, then click **Save**. The saved address is verified. If you typed a unit and the match leaves it out of the street, check the **Unit** box.

   ![Possible matches under the address fields](images/verify-bowler-address/matches.png)

3. If no match is right, choose **Keep what I typed**. The address is saved as not verified. Tick **This address can't be verified** to take it off the unverified count. A new address from the software puts it back.

   ![Keep what I typed, with the can't be verified box](images/verify-bowler-address/keep-typed.png)

4. After a save, the next bowler opens. Click **Skip** to move on without saving. If you changed a field, the page asks before it drops your change.

A result marked as only part of the address cannot be picked. If the lookup is not available, you can try again, or save what you typed and check it later.

On a phone, the list sits above the open bowler.

![The page on a phone](images/verify-bowler-address/phone.png)

## When an address does not reach the software

Only US addresses of bowlers who are in the software are sent. A note on the bowler says when a send did not happen.

![The note on a bowler whose send did not run](images/verify-bowler-address/not-sent.png)

| Note | What to do |
| --- | --- |
| Waiting to be sent to the software. | Nothing. It is on its way. |
| Sending failed, or The send did not run. | Click **Try again**. Save any change first. |
| Street and unit, or city, is too long for the software. | Shorten them and save again, or fix it in the software. |
| The address there changed first. | If the next sync does not bring it here, fix it in the software. |

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "Someone else changed this bowler first." | The bowler was reloaded. Look up again. |
| "The save may or may not have gone through." | Click **Reload** and check the address before you save again. |
| "This bowler is no longer here." | The record was removed. Pick another bowler. |
| "Lookup isn't available right now." | The map service did not answer. Try again, or keep what you typed. |
| A **Save** button that is grayed out | Choose a match, or keep what you typed. |
| No form, only the address | You may view addresses but not verify them. |

## Related

- [Management Portal](management-portal.md)
