# Oil Patterns

The list of every oil pattern NEBA has on file, in the Management Portal under **Seasons** > **Oil Patterns**. You can find a pattern, add one, correct it, delete one that no tournament uses, and see which tournaments use each.

## Prerequisites

| To | You need |
| --- | --- |
| Open the list and a pattern's page | `OilPatterns.View` |
| Add a pattern | `OilPatterns.Create` |
| Change a pattern | `OilPatterns.Edit` |
| Delete a pattern | `OilPatterns.Delete` |

Admins, Webmasters, Managers and Tournament Directors have all four. Each is enforced by the `Permission:{value}` policy in [`docs/policies/README.md`](../policies/README.md). If you may look but not change, the buttons are not there.

## Find a pattern

![The Oil Patterns list](images/oil-patterns/list.png)

- **Search by name** finds any part of a name, in capitals or not.
- **Distance**, **Ratio** and **Volume** each have two handles. Drag them, or select one and press the arrow keys. A handle left at an end means no limit: while the left **Distance** handle is at 28 ft, shorter patterns show too, and while the right one is at 58 ft, longer ones do. Ratio uses the higher of the left and right ratios.
- Click a column name to sort by it, and again to reverse the order. **Category** sorts by distance category, then ratio category.
- **Clear filters** removes the search and the sliders. Your sort stays.
- The list shows 25 patterns a page. The address keeps your search, filters, sort and page, so you can bookmark it or reload it.

![The list after filtering](images/oil-patterns/filtered.png)

On a phone, the list shows the name, distance and volume. Tap the arrow on a row for the rest.

## Add a pattern

1. Click **Add pattern**.
2. Fill in the name, distance, volume and the two ratios. All are required.
3. If the pattern is in Kegel's pattern library, paste its Kegel ID or the address of its page there. Leave it blank for a pattern that is not.

   ![The Add oil pattern page](images/oil-patterns/add.png)

4. Click **Add pattern**. The pattern's page opens.

You can also add a pattern while choosing one for a tournament: see [Set a Tournament's Lane Pattern](lane-pattern.md).

| Field | Allowed |
| --- | --- |
| Name | Up to 63 characters |
| Distance | 1 to 60 feet |
| Volume | Above 0 and below 100 mL, up to 3 decimal places |
| Left and right ratio | 0 or more and below 100, up to 2 decimal places |

### The Kegel check

When you save a pattern with a Kegel ID, the site looks it up in Kegel's library.

| What you see | What it means | What to do |
| --- | --- | --- |
| "Saved, but check the name. Kegel lists this pattern as '...'." | The pattern was saved. Kegel uses another name for this ID. | Check that you pasted the right ID. Change the name if Kegel's is right. |
| "Saved, but the Kegel ID was not checked..." | The pattern was saved. Kegel's site did not answer. | Open the Kegel link on the pattern's page and check it yourself. |
| "Kegel has no pattern with this ID." | Nothing was saved. | Copy the address again from Kegel's library. |
| "This Kegel ID does not open a pattern." | Nothing was saved. | Copy the address of the pattern's own page. |
| "A pattern with this Kegel ID already exists." | Nothing was saved. The library already has it. | Find it in the list. |

![A saved pattern with a Kegel warning](images/oil-patterns/warning.png)

## Change a pattern

1. Click the pattern's name in the list.
2. Change the fields and click **Save changes**.

![A pattern's page](images/oil-patterns/pattern.png)

A change shows on every tournament that uses the pattern, including past ones. **Used by** lists them.

If someone else saved the pattern after you opened it, yours is refused with "Someone else may have changed this pattern." Your typing stays on the page. Copy what you need, click **Reload** to see their version, then make your change again. **Reload** replaces your typing.

## Delete a pattern

You can delete only a pattern that no tournament uses. While one does, **Delete pattern** is grayed out and says how many.

![Delete pattern grayed out](images/oil-patterns/delete-blocked.png)

Otherwise click **Delete pattern**, then confirm. This cannot be undone.

![Confirming a delete](images/oil-patterns/delete-confirm.png)

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No **Oil Patterns** link | You don't hold `OilPatterns.View`. If you were just given it, sign out and in again. |
| "Oil patterns could not be loaded" | The list did not load. Click **Try again**. |
| "This pattern could not be loaded." | The pattern's page did not load. Click **Try again**. |
| "No patterns yet" | The library is empty. |
| "No patterns match" | Your search or filters leave nothing. Widen a range or click **Clear filters**. |
| "Oil pattern not found." | Someone deleted it, or the address is wrong. |
| "The pattern may or may not have been added." | The connection failed during an add. Check the list before adding it again. |
| "The save may or may not have gone through." | The connection failed during a save. Copy what you need, then click **Reload** to check. |
| "The pattern may or may not have been deleted." | The connection failed during a delete. Click **Reload** to check. **Reload** replaces unsaved changes, so copy them first. |
| "A pattern with this Kegel ID already exists." | Another pattern has that ID. Correct the ID, or use the other pattern. |
| "This pattern cannot be deleted. It is used by: ..." | A tournament took the pattern after you opened it. Remove it from that tournament first. |
| "Discard unsaved changes?" | You typed something and did not save it. |

## Related

- [Set a Tournament's Lane Pattern](lane-pattern.md)
- [Management Portal](management-portal.md)
- [`docs/policies/README.md`](../policies/README.md)
