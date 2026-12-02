# Tournament Portal: exploration and decisions

**Living document.** It guides the Tournament Portal across its releases. It is not an implementation plan: each ticket gets its own plan and links here.

| | |
| --- | --- |
| Started | 2026-12-01 |
| Last revised | 2026-12-01 |
| Status | Exploration. Nothing built |
| Next | v1.6.0. Tickets drafted in [tournament-portal-v1.6.0-issues.md](tournament-portal-v1.6.0-issues.md) |

**How to use it**

- **Section 15 is the decision log, and it wins** when another section disagrees. Fix the other section.
- Add a decision with the next number. To change one, add a new decision and mark the old one *Superseded by D-n*. Never reuse a number or delete a row.
- **Section 14 holds what is open.** When one is settled, move it to section 15.
- Sections 3, 4 and 13 are snapshots of code on 2026-12-01. Check the code before relying on them. Section 3 matters most once nebamgmt-v3 is gone, since it is the record of what that software did.
- **(inferred)** means it follows from the code but was not reproduced. Nothing was run.
- "The desktop" and "v3" both mean nebamgmt-v3.

Read for this document:

| Source | Version |
| --- | --- |
| nebamgmt-v3 | `main` at `8f8d9a5` |
| neba-website | `main` at `e0114897` (v1.4.1), the production code |
| neba-website, legacy write rules | `release/v1.5.0` at `81ffe9d0` |
| Management Portal plan and design README | branch `293-feature-management-portal-layout-navigation-and-access`, read 2026-12-01 |
| tournament-director (Megabucks) | `main` at `0feb4e1` |

The TD's Excel workbook was reviewed on 2026-12-02. Section 8 is out of date: the [design guide](../../design/tournament-portal/README.md) (D-59 to D-73) and tickets #313 and #315 to #320 replace it. NEBA no longer gives credits (D-67), so the credit rows below are history.

## Contents

1. [Recommendation](#1-recommendation)
2. [Does the main page / portal distinction make sense?](#2-does-the-main-page--portal-distinction-make-sense)
3. [What the desktop tournament portal does today](#3-what-the-desktop-tournament-portal-does-today)
4. [What the website does today](#4-what-the-website-does-today)
5. [Where each thing should go](#5-where-each-thing-should-go)
6. [Creating a tournament and lane patterns](#6-creating-a-tournament-and-lane-patterns)
7. [What the portal would look like](#7-what-the-portal-would-look-like)
8. [Reports and lineage](#8-reports-and-lineage)
9. [Live updates, offline and concurrency](#9-live-updates-offline-and-concurrency)
10. [Permissions](#10-permissions)
11. [Moving off nebamgmt-v3](#11-moving-off-nebamgmt-v3)
12. [Suggested order of work](#12-suggested-order-of-work)
13. [Problems found along the way](#13-problems-found-along-the-way)
14. [Open questions](#14-open-questions)
15. [Decision log](#15-decision-log)

## 1. Recommendation

**Build a separate Tournament Portal, inside the same website, on the Management Portal's frame.** (D-2; an earlier draft recommended one module in the Management Portal.)

The dividing line becomes one sentence:

> **Announcing** a tournament is the public site. **Running** one tournament is the Tournament Portal. **Anything across tournaments or people** is the Management Portal.

Flow: a TD opens the tournament's public page like anyone else. Because they are signed in with permission, the page has **Open in Tournament Portal**. It lands on that tournament's overview, with a sidebar for that tournament only and a link back to its public page.

### Separate portal or module?

| Point | Module in the Management Portal | Separate portal | Favors |
| --- | --- | --- | --- |
| The Management Portal's own rule | Its docs accept a module for "records or compliance work across many items". Running one event is not that | Has its own purpose | Separate |
| Sidebar | Draws a fixed list of module links. A link cannot hold a tournament ID, so a second menu must be added | The sidebar *is* the tournament | Separate |
| Permissions | One view permission opens everything under a module. Splitting desk, scores and finals means several modules, each of which shows in the sidebar | Each area is its own entry with its own permission | Separate |
| Who uses it | Puts desk and score helpers in the shell that holds addresses, SSNs and 1099s. Access is still checked, but they do not belong there | Helpers never enter it | Separate |
| Offline | Every `/management` response is `no-store` | Score entry can have its own caching and service worker scope | Separate |
| Device | Desktop work, dense tables | Tablet at the desk, phone on the lanes | Separate |
| Home | Waiting work across modules | This tournament's readiness and squads | Separate |
| Bloat | Adds about seven areas to about eight planned modules | None | Separate |
| Cost | Cheapest to start | Must first make the frame reusable | Module |
| Getting around | One portal | Two, though managers are the main people who use both | Module |

### Is it overkill?

- **No**, as a second area of the same website and API, sharing one frame. The frame is small: a module list, layout, sidebar, drawer script and access lock. #293's docs already list what is specific to Management: the name, home link, prefix, module list and policy names. The portal's routes start with the tournament, so the lock must match a pattern instead of a prefix (section 7).
- **Yes**, as a separate application, sign-in, deployment or a copied frame.

**Nothing changes in #293.** Its rule is not to parameterize the frame until there is a second portal. The first Tournament Portal ticket does that, with no change in how the Management Portal behaves. The two real design differences are the sidebar, which needs the current tournament, and that pattern.

**Choose a module instead if** you expect to ship only setup and reports, and leave check-in, lanes, scores and finals elsewhere for good. Since the goal is retiring nebamgmt-v3, that is not the plan.

## 2. Does the main page / portal distinction make sense?

Yes. Ask in order and stop at the first yes:

| # | Question | Goes to |
| --- | --- | --- |
| 1 | Does it cover many tournaments, or people outside a tournament? | Management Portal |
| 2 | Is it part of running the event: setup for it, squads' check-in, lanes, scores, finals, closing out? | Tournament Portal |
| 3 | Does it describe the tournament to bowlers? | Public page, edited in place by permission |

For running data, **public pages only show; the portal changes**. A lane assignment or score is one fact with two views.

This updates the Management Portal rule ("if there is a public page where the result shows, the edit stays there"). That rule still holds for editing content, such as a name, date, logo or sponsor. It does not work for running an event, where nearly everything shows publicly in the end. "The same action never lives in both places" still holds everywhere.

**Score entry is in the portal** (D-11), not on the public scores page: one rule instead of an exception, and it keeps everything that changes running data in one place. A score helper gets an **Enter scores** link from the public page and sees only the overview and Scores in the sidebar.

## 3. What the desktop tournament portal does today

### Shape

A tournament is opened from Tournaments > Open (list by year). The portal is one shared form (`Tournaments/NEBA.Tournaments.UI/TournamentPortal.cs`) with thin singles and team versions. It is a menu bar plus a **squad dropdown**. Each menu item opens its own window, many of them for the selected squad.

| Menu | Items |
| --- | --- |
| File | Complete, Exit |
| Edit | Oil Pattern |
| Membership | Add Bowlers, Find Bowlers, Update Membership |
| Squad | Check-In, Reservations, Qualifying Scores (hidden once complete) |
| Finals | At Large Projection (more than one squad, not complete), Cut Scores, Match Play Seeding, High Out of Money |
| Stats | Qualifying (only once complete), Match Play, Results, Summary |
| Financials | Add Bowler Credit, Add Bowler Debit |
| Top level | Live Scoring Url; Jobs (permission: Retrigger Website Sync Job) |

### Creating a tournament

Four forms: Singles, Doubles, Trios, Baker. Squads are added on the same form, and at least one is required.

| Field | All | Singles | Team |
| --- | --- | --- | --- |
| Name (without the year), start, end, bowling center, entry fee | x | | |
| Games per squad, squad cut ratio, finals ratio | x | | |
| High game credit ratio (optional), points for entering | x | | |
| Counts for yearly stats, live scoring URL | x | | |
| Oil pattern (name, length, volume, left and right ratio; optional) | x | | |
| Squads (date and time, within the tournament dates) | x | | |
| Type: Standard, Non-Champions, Senior, Women, Champions, Invitational, Masters, Youth, Senior with Women | | x | |
| Finals format: Bracket or Eliminator | | x | |
| Finals format: Team/Baker Bracket or Team/Baker Eliminator | | | x |
| Team size, over/under, Baker | | | x |

**After creation, only the oil pattern and live scoring URL can be edited.** Squads can never be changed or removed.

### Squad: reservations

- Lane grid for the squad. Pick an open spot, find or add a bowler, and it holds the spot unpaid.
- Delete, move to another lane, copy to clipboard, release a lane lock. Counts of reservations and openings.
- Locked once the tournament is complete or (team) the squad's teams are assigned.

### Squad: check-in and lane assignment

One form does both (`SquadLaneAssignmentsForm`, `SquadCheckInForm`).

- **Check in** from the list, an open lane, or an existing reservation. Search filters out bowlers already on the squad and applies the type's eligibility rule.
- **Eligibility:** Non-Champions (no title), Senior (50+), Women, Champions (has a title), Youth (under 18), Senior with Women (50+ or female), Invitational (3+ results). The check is skipped on submit for Invitational.
- **Bowler panel:** name, address, distance from the center, birth date, age, email, edit link. Open tasks. Last membership and expiration.
- **Membership:** renewal is forced when the membership expired before the squad date.
- **Money:** entry fee + membership - credits = amount due. Credits used become a debit.
- **Group check-in:** add other bowlers to one transaction. Failures are handled bowler by bowler while the others save.
- Creates tasks for an unverified address or missing birth date.
- **Move** a bowler to another lane. **Delete** a check-in: refused if the bowler has scores on the squad; reverses the credit use; optionally deletes the membership bought with it.
- **Lane locks** per squad and lane, held by user name in the database, with release-one and break-all.
- **Lanes out of play** by pair.
- **Counts:** entries, re-entries, seniors, super seniors, women, Hall of Famers, reservations, openings.
- **Lists:** memberships paid, credits used. **Copy assignments** to the clipboard for the Google Sheet (lane, bowler ID, name, side cut for singles).
- Read only once complete. Manual refresh only.

### Squad: teams (doubles, trios, Baker)

**Assign Teams** groups paid check-ins into teams in lane order. The count must divide by team size. If a bowler was on a different team in an earlier squad, the old team **forfeits** after a confirmation; an identical team is a **re-entry**. Teams lock the squad's reservations and check-ins and cannot be undone. Scores cannot be entered until teams are assigned.

### Squad: recap sheets

Print or preview one, selected or all, plus a sample. Separate layouts for singles, doubles, trios and Baker, with champion and Hall of Fame marks, side cut, lanes for each game and the live scoring URL.

Lane movement options: same skip, staggered skip, left-goes-left/right-goes-right, alternate pairs (singles), and the fixed USBC schedule (Baker). The base skip depends on lanes used and can be overridden. If a bowler would revisit a pair the skip is raised until it works, or an error is shown. A team of five is treated as Baker even without the flag.

### Squad: qualifying scores

- Grid of paid check-ins by game, filled from the **Google Sheet through the clipboard** or typed. A blank is a DNF. Scores are 1 to 300 with no gap between games.
- Save replaces the squad's scores: updates, adds, and removes rows not in the save. Then it notifies the website.
- Bowlers whose scores fail validation are shown in red and the rest save.

### Finals

Everything here is **calculated each time and not saved**.

- **Cut Scores:** entries, finalists, leader; squad qualifiers; side cuts; at large; cashers; missed cut; roll-offs. Rules differ by type and by season (2019, 2020-21, 2022, 2023-25, current; current side cut ratio 1:7). Finalist tiers: 4, 6, 8, 12, 16, 24, 32, 40, 48, 56, 64. Byes by tier.
- **At Large Projection:** before the last squad bowls; projected cut, entries to the next tier, first out. Printable.
- **Match Play Seeding:** seeds, byes, outside the cut. Roll call report and CSV export. The business layer can reseed for a missed roll call.
- **High Out of Money:** high game spots, high side cut, missed cashing. Assigns a taxable **credit** (default $50, split on a tie, expires at the end of that month next year). The first bowler out is excluded because they win a ball; that is hard-coded.

### Stats

- **Qualifying:** after completion, edit only.
- **Match Play:** one row per bowler per round (result, score, games, high game), typed or pasted from the Google Sheet. Baker finals store results only. Rounds differ for Masters (double elimination) and Invitational (round robin).
- **Results:** place, money, Bowler of the Year points, side cut points; typed or pasted. A high qualifier mark adds $75 and 5 points. Team money is split by team size.
- **Summary:** payout, entries, unique bowlers, average distance, membership updates, qualifying and match play averages by squad and round.

### Completing

1. (Team) Saves team high games.
2. Adds a results row with the entry points for everyone who bowled but has none. Baker uses paid check-ins.
3. Converts scores to stats, **then deletes the game-by-game scores** (emailed to tech and backed up to a local file first).
4. Deletes unpaid reservations and lane locks.
5. Creates an "SSN missing" task for bowlers at $600 or more in the year with no SSN.
6. Notifies the website.

There is no reopen, no cancel and no checklist beyond a confirmation.

### Jobs

Resend New Tournament, Tournament Completed, Squad Scores, Stats Updated, Results.

### Singles and team differences

| | Singles | Team |
| --- | --- | --- |
| Side cuts | Senior, super senior, women, by type | None |
| Identity on the grid | Age and gender | Age only for over/under |
| Teams | No | Assign, forfeit, re-entry, lock |
| Recap options | Alternate pairs, left/right | Left/right at 32+ lanes; USBC for Baker |
| Result entry | Per bowler, with side cut points | Per team, split to bowlers |
| Qualifying scores | Per bowler | Per bowler, totaled by team; Baker has none |

### Done outside the software

Live score entry, brackets, side-cut management by helpers, match play itself, payout and points calculation happen in the Google Sheet or elsewhere. Lineage does not exist in the nebamgmt-v3 C# code. Cups are a separate menu; Series replaced them on the website.

## 4. What the website does today

| Area | State on `main` |
| --- | --- |
| Create / edit tournament | Built. Name, type, dates, previous tournament, stats flag, center, entry fee, added money, registration URL, pattern and reveal time, logo |
| Cancel, truncate, delete | Built, buttons on the public tournament page |
| Sponsors | Built, on the public tournament page |
| Public tournament page | Details, pattern (hidden until reveal), eligible bowlers (Invitational), results, entry count. No squads, lanes or scores shown |
| Team eligibility check | Built |
| Pattern library | Create and list only, inline in the tournament form. No edit, no page |
| Squads | Domain and table only. Rows come from the desktop sync. No endpoint or screen |
| Squad scores | Table only, filled by the desktop sync. `ScoreCard` is designed, not built |
| Registration / check-in / Entry | Designed in part (`registration.md`), nothing built |
| Cuts, match play, seeding | Nothing. `squad_scores` deliberately excludes match play |
| Results | Table, filled by the sync. Going forward a job is meant to derive them from match play |
| Completion | Domain method, called only by the desktop sync |
| Bowlers | Search and titles only. No create or edit |
| Memberships | Synced from the desktop. No endpoints |
| Credits, debits, tasks | Nothing |
| Bowling centers | List, with lane ranges |
| Live updates | None. `backend.md` intends SSE for public scores and WebSocket for entry |
| Optimistic concurrency | Only on Series |

Roles that exist: Admin, Webmaster, Manager, Tournament Director, Journalist, Member.

## 5. Where each thing should go

Legend: **Public** = public site. **Portal** = the Tournament Portal. **Mgmt** = the Management Portal. Order of questions: section 2.

### Set up

| Function | Goes to | Notes |
| --- | --- | --- |
| Create / edit tournament basics | Public (keep) | Section 6 |
| Squad dates, times and max entries | Public, on edit | Bowlers need them ahead. Optional at creation. **Not before cutover**, see section 11 |
| Sponsors, logo, added money | Public (keep) | |
| Cancel, delete | Public (keep) | |
| Games, cut and finals ratios, high game ratio, entry points, finals format | Portal: Setup | Not needed to announce a tournament |
| Live scoring URL | Drop in time | Replaced by the public scores page and its QR code. Needed on recaps until then |
| Actual lane pattern and reveal time | Portal: Lane pattern | **v1.6.0** (D-37). Section 6 |
| Pattern library | Mgmt | Section 6 |
| Lanes out of play | Portal: Squad | Save it per squad; today it is in one computer's memory |

### Before and during squads

| Function | Goes to | Notes |
| --- | --- | --- |
| Reservations | Portal: Squad | Same grid as check-in in the desktop. A third-party reservation feed is planned in `backend.md` |
| Check-in, membership, credits, payment | Portal: Squad | |
| Lane assign, move, unassign | Portal: Squad | Drag and drop, as in Tournament Director. Same page as check-in. Section 7 |
| Public lane assignments | Public, read only, live | Name and lane, only while Scheduled. Staff see a link to the portal's squad page |
| Delete check-in / refund / DNF | Portal: Squad | `registration.md` already decides delete for a refund, DNF otherwise |
| Find, add, edit bowler | Portal: Squad | Also needed as its own Management module; share the form |
| Update membership with no check-in | Mgmt: Membership | Not tournament work; link to it |
| Manual credit or debit | Mgmt: Financials | Not tournament work; link to it |
| Assign teams, forfeits | Portal: Squad | Entry replaces Teams. Show the teams that would forfeit before saving |
| Recap sheets | Portal: Squad | Store the movement option per squad so recaps, lanes by game and score entry agree |
| Copy assignments to the Google Sheet | Portal: Squad | Keep until the sheet is gone |
| Entry counts, memberships paid, credits used | Portal: Squad and Reports | |
| Lane lock release / break | Drop | Replace with save-time conflict checks |
| **Score entry** | **Portal: Scores** | One permission. Autosave per score. "Enter scores" link on the public page |
| Live scores and standings | Public, live | |
| Paste scores from the Google Sheet | Portal: Scores | Fallback and bulk repair. A different action from entering a score. Show a preview of what changes |

### Finals

| Function | Goes to | Notes |
| --- | --- | --- |
| Cut scores, projection | Portal: Finals | Working view for staff |
| Public cut line and projected cut | Public, read only | Optional; your call |
| Roll-offs, roll call, seeding | Portal: Finals | **Save** the confirmed seeding; the desktop recalculates it every time |
| Match play entry | Later (D-23) | Results stay on the legacy backfill until match play moves |
| Public bracket | Public, read only, live | Later |
| High out of money credits | Portal: Finals | Money, and taxable |
| Side pots / brackets run by helpers | Portal: reserved | Out of scope now |

### Close out and after

| Function | Goes to | Notes |
| --- | --- | --- |
| Prize fund | Portal: Prize fund | 1.0 sets amounts only. Section 8 |
| Points | Portal: Close out | Follows a pattern. Section 8 |
| Public results | Public (keep) | |
| Complete | Portal: Close out | With a checklist |
| Truncate | Move to Close out | Same decision as Complete. Move when Complete ships so it never lives twice |
| Correct qualifying, match play, results after completion | Portal: Close out | Higher permission, reason required. `tournament-results.md` currently plans no edit |
| Summary | Portal: Reports | |
| Lineage | Portal: Reports | Section 8 |
| TD's Excel reports | Portal: Reports | Section 8 |
| Retrigger sync jobs | Drop at cutover | Until then they stay in the desktop |
| Threshold / SSN follow-up | Mgmt: Tax | Already planned. v3 hard-codes $600; the Management Portal milestone uses $2,000 starting 2026. Close out may show a count and link only |

## 6. Creating a tournament and lane patterns

### Create stays small

Your instinct is right. The website's form has what a bowler needs to see. None of the extra desktop fields are needed to announce a tournament; the desktop requires them only because it has no edit screen.

- **Public create / edit:** today's fields plus optional squad dates, minus the actual pattern (below).
- **Type replaces four fields.** The website's type already carries team size and covers Baker, over/under and most desktop singles types.
- **Portal Setup:** games per squad, squad cut ratio, finals ratio, high game credit ratio, entry points, finals format.

Make the missing pieces visible instead of required. Each is needed by a point in time, not at creation:

| Needed before | Must be set |
| --- | --- |
| Reservations or check-in | Center with lanes, squad, entry fee |
| Recap sheets and score entry | Games per squad, lane movement option |
| Cuts | Squad cut ratio, finals ratio, side cut rules |
| High out of money | High game credit ratio |
| Close out | Finals format, entry points, pattern |

The schedule page can show staff "2 tournaments this month are missing setup". Defaults by type, or copied from the previous tournament link that already exists, would remove most typing.

Settings also need **locks**: games after the first score, entry fee after the first paid check-in, ratios after seeding is confirmed. A change after that needs a higher permission and a recorded reason.

### Lane patterns

**Agree on both of your ideas**, split three ways:

| Piece | Where | Why |
| --- | --- | --- |
| Pattern library | Management Portal module: list, create, edit, retire | Spans tournaments, staff only. Create moves out of the tournament form so it does not live twice |
| Length / ratio category | Stays on public create / edit | What bowlers see when it is announced |
| Actual pattern, per round, with reveal | Portal: Lane pattern | Hidden until reveal, chosen later, often by someone else, and the model already supports different patterns per round |

Setting it is part of running the event, so it goes in the portal even though bowlers see it after the reveal. Trade-off: someone adding a pattern mid-setup goes to another page. A "New pattern" link that returns to the pattern page covers it. Until the library module exists, adding one stays in the pattern page.

Editing a library pattern should not rewrite history. Retire or version a pattern that a completed tournament used.

## 7. What the portal would look like

### Routes

**Website (D-20).** `/tournaments/{id}/portal` and below. (The PO wrote `/tournament/:id/portal`; the existing site uses the plural.)

```
/tournaments/{id}                              public page, live lanes, "Open in Tournament Portal"

/tournaments/{id}/portal                       overview: readiness, squads, what needs doing
  /lane-pattern                                actual pattern and reveal (v1.6.0)
  /setup                                       running settings
  /squads/{squadId}                            check-in and lanes: unassigned list, pairs, check-in modal, recaps
  /squads/{squadId}/scores                     score entry; paste / repair
  /finals                                      cuts, projection, roll call, seeding, high out of money
  /prize-fund                                  amounts; compare with recorded results
  /close-out                                   points, checklist, complete or truncate
  /reports                                     summary, lane usage, TD reports
```

- There is no portal list page. The way in is the tournament's own page. "Needs setup" and "needs closing out" lists can show on the schedule page to staff.
- #293's lock, headers and refusal match a leading path (`/management`). Here the tournament ID comes first, so making the frame reusable means **matching a route pattern** instead. It must cover unknown addresses under `/portal`, and must not catch `/tournaments/{id}/edit` or other public pages. `robots.txt` needs `Disallow: /tournaments/*/portal`.
- Offline: a service worker would be scoped to one tournament's portal, which suits it.

**API (D-21).** REST, following the website's rules: resources and verbs, no `/api` prefix, no version in the path, no "portal" in the path. The API does not know about the portal. Illustrative:

| Purpose | Route |
| --- | --- |
| Public lane assignments | `GET /tournaments/{id}/squads/{squadId}/lane-assignments` |
| Public stream | `GET /tournaments/{id}/events` |
| Staff registrations | `GET`, `POST /tournaments/{id}/squads/{squadId}/registrations` |
| Change or remove one | `PUT`, `DELETE .../registrations/{registrationId}` |
| Assign or clear a lane | `PUT`, `DELETE .../registrations/{registrationId}/lane-assignment` |
| One score | `PUT`, `DELETE /tournaments/{id}/squads/{squadId}/scores/{bowlerId}/{game}` |
| Prize fund | `GET`, `PUT /tournaments/{id}/prize-fund` |
| Pattern library | `/oil-patterns` (exists) |

Public and staff data are **separate resources**, not one response that hides fields by permission, so a cached or streamed public answer can never hold private data. `/legacy` routes keep their own shape until they are deleted.

### Page notes

- The squad is in the URL and picked by tabs, replacing v3's dropdown.
- Tournament Director's `TournamentLayout` and session tabs are the closest existing design. `dash-tournament-day.html` is the idea page for the overview.
- The squad page is tablet first, scores phone first. Recaps and roll call need real print layouts.

### One squad page: check-in and lanes together

**Direction (product owner, subject to change at design):** one page, as in nebamgmt-v3, built around Tournament Director's lane screen.

- Lane pairs with drag and drop to assign, move and remove, beside an **unassigned list**.
- A button, like Tournament Director's add registration, opens a **modal** that creates a check-in. It may start with a bowler search. A lane may be chosen there, or left empty.
- A new check-in with no lane appears in the unassigned list, ready to drag.

The other option considered was two pages, one for checking in and one for lanes.

| | One page (preferred) | Two pages |
| --- | --- | --- |
| Desk flow | Check in and place a bowler without leaving | Switch pages for every walk-up |
| Seeing openings while checking in | Always visible | Not visible |
| Familiar to staff | Yes, from v3 | New habit |
| Two people splitting the work | Works. Both see changes live | Slightly cleaner |
| Private data | Only in the modal, loaded when it opens | Kept to its own page |
| Phone and tablet | Harder: unassigned, pairs and modal on one screen | Simpler screens |
| Code | Larger page; keep modal and grid as separate components | Smaller pages |

**Recommendation: one page.** The earlier argument for two was separate permissions and keeping private data away from the lane grid. A modal answers both: someone with only `AssignLanes` sees the grid without the add button, someone with only `CheckIn` cannot drag, and the modal's data comes from its own endpoint with its own permission. The grid's endpoint returns no birth date, credits or payment amounts.

**Mock up both at design time**, with the same three tasks so they can be compared: check in a walk-up and place them, check in a group of three, and move a bowler when a pair breaks down. Try them on a tablet and at phone width, with a full squad and with two staff working at once.

Left for that design:

- The modal's flow. Section 3 is the input: search, add or correct a bowler, membership renewal, credits, group payment, amount due.
- **Reservations:** whether one holds a lane as in v3, how it looks on the grid, and how it becomes a check-in.
- **Teams:** v3 derives teams from lane order. With drag and drop and an unassigned list, decide whether partners are declared in the modal (the planned `Entry`) and move together.
- How v3's reservations and check-ins map to the website during mirroring. v3 requires a lane text on every check-in (`Assignment` is not nullable); confirm what an unassigned bowler looks like there.

### Spot letters

**Decided (D-38)** for when lanes are assigned on the website. Not used in v1.6.0, which keeps v3's letters as sent. The odd lane is the left lane, the even lane the right. Spots fill in this order, and the lane each letter is on:

| Max per pair | Fill order | Left (odd) | Right (even) |
| --- | --- | --- | --- |
| 2 | A, B | A | B |
| 3 | A, C, B | A B | C |
| 4 | A, C, B, D | A B | C D |
| 5 | A, C, B, D, E | A B | C D E |
| 6 (open, Q-49) | A, C, B, D, E, F | A B **E** | C D **F** |
| Baker | Whole team | A B C D E | AA BB CC DD EE |

**Six to a pair is open (Q-49).** The letter is given as each bowler is placed, before anyone knows whether the pair ends with 5 or 6. The PO wants 5 to be A B / C D E. Six is allowed at one time only, when every pair has 6.

| Option | A pair of 5 | A pair of 6 | Note |
| --- | --- | --- | --- |
| 1. D-38 as written | A B E / C D | A B E / C D F | Five is not A B / C D E |
| 2. Like v3 | A B C / D E | A B C / D E F | Same letters as v3. Five is not A B / C D E, which matters little if every pair has 6 |
| 3. Sixth goes left | A B / C D E | A B F / C D E | Nobody placed earlier changes; F sits on the left |
 to 5 match Tournament Director. To check at design:

- **Max 2** is one bowler on each lane of the pair (PO confirmed).
- **E changes lanes** between 5 and 6, and **B** between 2 and 3. If the max per pair can change after bowlers are assigned, decide whether they move, keep their letter, or the change is refused.
- **Different from v3** at six to a pair, where v3 uses A B C / D E F. Recaps, the Google Sheet and anyone used to the old letters are affected.
- **Doubles and trios:** filling one bowler at a time would split partners across lanes, and v3's small-center doubles pairs A-D, B-E, C-F. Dropping a team should place the whole team. Decide which letters partners take for each max.

For reference, v3's letters:

| Case in v3 | Odd lane | Even lane |
| --- | --- | --- |
| Singles, 32+ lanes | A B | C D E |
| Singles, under 32 lanes | A B C | D E F |
| Doubles, 32+ lanes | A B | C D |
| Doubles, under 32 lanes | A B C | D E F |
| Trios | A B C | D E F |
| Baker | A B C D E | AA BB CC DD EE |

v3 has no "max per pair"; its table is the maximum.

### Team check-in (open, Q-14)

**v3 today:** bowlers on a team check in one by one, as in singles. Pressing Assign Teams creates the teams from lane order, finds re-entries, and forfeits earlier teams that changed partners. The PO wants to change this on the website. Not settled.

| Option | How it works | For | Against |
| --- | --- | --- | --- |
| A. As v3 | Check in bowlers, derive teams from lanes later | Familiar, nothing to learn | A wrong lane makes a wrong team; forfeits are found late; cannot be undone |
| B. Team first | Check in the whole team at once, **each bowler with their own payment** | Team is known at once; re-entry and forfeit show at the desk; whole team drags as one | Needs a path when a partner is late or unknown |
| C. Bowler first, join later | Check in a bowler, then add them to a team, or mark "needs a partner" | Handles late partners | More steps; unfinished teams to chase |

**Suggested starting point: B, allowing an incomplete team.** The team is the Entry that `registration.md` already plans, and each bowler keeps their own Registration with their own payment, membership and credits. So "the team is checked in but one partner has not paid" is an ordinary state: 2 of 3 paid. C's late partner becomes an Entry with an open place.

To discuss: one person paying for everyone; a team with a place open at squad time; a partner swap before and after bowling; undoing a forfeit (#81); a re-entry reusing the same team; Baker substitutes, if allowed; team eligibility (the website already has a checker).

### Public lane assignments

- Update as bowlers get pairs. Find-my-name search matters more than the full grid on a phone.
- **Shown only while the status is Scheduled.** Completed, Truncated and Cancelled end it. Enforce this in the API (no data, stream closed), not only by hiding the page. The link leaves the tournament page, and a saved link explains that the event is over.
- The stored assignments are kept for staff; only public display ends.
- The desktop event for completion must therefore also update the public page.

## 8. Reports and lineage

> **Superseded on 2026-12-02.** The TD's workbook was reviewed. See the [design guide](../../design/tournament-portal/README.md)'s Reports section and decisions D-59 to D-73. Lineage keeps its name (D-60); the rename suggested below was not taken.

For each file, record:

| Question | Why |
| --- | --- |
| Who receives it, and when? | During, closing out, or season-level |
| Which columns come from data we hold, and which are typed? | Typed columns need a screen |
| Does it hold names with money? | Decides permission and whether it can be emailed |
| Is it one tournament or many? | Many tournaments means a Management Portal report |
| Is the file itself required (sent to a center)? | Export or print versus a page |

Likely candidates from what the desktop computes already: summary, memberships paid, credits used, entries and re-entries by squad, payouts, high out of money, roll call, projection.

**Lineage.** Assuming it means games bowled that the center bills for:

- Rename it in code. The website's ubiquitous language already uses **Lineage** for the chain of editions of one tournament. Suggest **Lane Usage** or **Games Billed**.
- Suggest a calculated games count (qualifying + match play) beside a **recorded** count, with a note for the difference. Practice, unpaid re-bowls, roll-offs, brackets and Baker team games mean a pure calculation can differ from the bill.
- Baker stores no qualifying scores, and match play scores may be missing, so some of it has to be entered.
- Decide whether the center's price per game belongs with it.

### Prize fund and points (D-24)

**Points** follow a pattern and can be a portal feature. The pattern still has to be written down.

**Prize fund 1.0 is only setting the amounts.** No formula. Series already has a prize fund and payouts on the website (`GET/PUT` prize fund, amount rules, corrections) and is the closest precedent.

**Reconciling with v3's result row.** v3 stores one `Payout` per bowler, and the website copies it to `TournamentResult.PrizeMoney`. Suggested for 1.0:

- Prize fund = what each place **should** pay. Result = what each bowler **was** recorded as paid. Keep them separate; neither overwrites the other.
- v3's result row stays right until results move. The portal **shows differences** and changes nothing.
- The comparison must allow for what is inside the row: team money split per bowler, ties, and the $75 high qualifier bonus. Not inside it: high game credits.
- Later, results take their amounts from the prize fund and the comparison goes away.

## 9. Live updates, offline and concurrency

### What to take from Tournament Director

| Pattern | Take it? |
| --- | --- |
| Messages say *something changed*, never what. The page refetches | Yes. Public pages can never receive private data by mistake |
| Publish only after the commit, and drop the cached answer before publishing | Yes |
| One score per request, checked by the server in one serializable transaction with retry | Yes |
| A live update never overwrites what a keeper is typing | Yes |
| Heartbeat, refetch on reconnect, poll as a fallback | Yes |
| Own rate limit for live routes, since a whole center shares one address | Yes |
| Lane moves checked on the server ("Lanes 1-2 are full", 409) | Yes |
| Skip stored per squad, shared by recaps and entry | Yes |
| In-process hub, one instance | **No**, the website can run several |
| Offline | **Not there.** Its notes list offline queueing as not built |

### What fits Blazor

The site is .NET 10. Both Server and WebAssembly are registered, but no page uses WebAssembly and `Neba.Website.Client` is empty. A Blazor Server page **already holds a WebSocket** (its circuit), so the question is really about render mode:

| Screen | Render mode | How it stays fresh | How it saves |
| --- | --- | --- | --- |
| Public lanes and scores | Interactive Server, as the site's rule says | API's SSE stream. The website server listens once and pushes through the circuit | Read only |
| Check-in, lanes, finals, setup | Interactive Server | Same | HTTP to the API |
| **Score entry** | **WebAssembly** | SignalR (WebSocket) | HTTP to the API, one score each |

- **The API publishes one SSE stream per tournament**, with the squad ID in each message. ASP.NET Core 10 supports SSE directly. Squads run one at a time, so the tournament page needs one stream, and each website replica needs only one connection per tournament, shared by its viewers.
- **Keepers use a WebSocket through SignalR** (D-30, PO's preference; matches `backend.md`). What it adds over SSE is two-way presence: who is entering which pair, and "Dana is typing here" before two people save. SSE would also work, as Tournament Director shows.
- **Saves stay plain HTTP even so.** Then online saves and the offline queue use one path, with one set of permissions, validation, audit and idempotency. The WebSocket only carries notices and presence, so losing it never loses a score. SignalR needs the same cross-replica fan-out as SSE, plus session affinity.
- Both channels are fed by the same event after the commit. `scorecard.md` (a save over SignalR per field) would change to match.
- **Score entry is WebAssembly because of offline**, not because of live updates. A Server page stops working when its connection does.
- Public viewers cost one circuit each, and phones drop circuits when they lock. Load-test with a full squad's worth of phones. If it struggles, public pages can become static pages with a small `EventSource` script, without touching the API.

### Check these before building it

| # | Found | Effect | Direction |
| --- | --- | --- | --- |
| 1 | A `/legacy` route queues a job. Hangfire looks for work every 30 s, and in Hangfire.PostgreSql 1.21.1 queuing a job does not wake an idle worker (from reading its source). `EnableLongPolling` is not set | The push after the save is immediate, but the job may wait up to 30 s to **start**, longer if all 3 workers are busy | Set `EnableLongPolling = true`: queuing then sends a Postgres `NOTIFY` that wakes every replica. Verify it keeps a listening connection happy on Azure Postgres. Consider a separate queue so slow jobs cannot block lanes |
| 2 | Max replicas is a setting (a code comment says 10); no Redis or messaging found | One replica's change does not reach viewers on another | Postgres `LISTEN/NOTIFY` as the fan-out |
| 3 | FusionCache has a Postgres second level but no backplane; default 1 hour | Another replica can serve its old in-memory copy **(inferred)** | Do not cache live data, or add a backplane |
| 4 | No session affinity found in `AppHost` | Blazor Server needs a user to stay on one replica | Confirm the deployed setting |
| 5 | API tokens are kept and refreshed by the website server | A WebAssembly page has no token | Route its saves through the website server |
| 6 | Audit events have a 64 KB limit per property | Bulk saves | Reuse the 50-row batching |

### Offline as its own feature

**Yes, it can be a separate feature, if score entry is built with four seams from the start.** Skipping them means rewriting the screen later.

1. Score entry is a WebAssembly page. *This is the one that cannot be added later.*
2. A save is one small command: squad, bowler, game, score, **the value the keeper saw**, and **an operation ID**.
3. The server treats a repeated operation ID as already done, and compares the value seen with the value stored.
4. The screen sends saves through one queue object. At first it only retries in memory; the offline feature makes it durable on the device.

The first three are useful online too: they give safe retry and conflict detection.

**What the offline feature then adds:** the page loads without a connection, the squad's lanes and scores are stored on the device, the queue survives a closed tab, sign-in is handled when it expires while offline, and conflicts have a screen.

**How it works with several people entering scores:**

| While offline | On reconnect |
| --- | --- |
| Two keepers enter **different** bowlers or games | Both save. Scores are independent, so this is nearly every case |
| Both enter the **same** score, same value | Saved once |
| Both enter the same score, **different** values | Not decided by who was last. Both values shown with name and time; a keeper picks from the paper recap |
| A bowler's **lane** changed | No conflict. A score belongs to the bowler and game, not the lane |
| A bowler was **removed** or marked DNF | Score held and shown for review |
| The squad or tournament was **completed** | Held for review, never dropped and never silently applied. Completing should warn when a device has not reported in |

**Check-in offline is a different problem**, and it happens at one desk where a wired connection or hotspot is possible. Two offline desks could take the same spot, spend the same credit or renew the same membership, and it puts personal data on a device. Suggest, in order: (1) a hotspot; (2) retry plus a printed list; (3) only if those fail, one device holds the squad's desk while offline, with a minimal roster and no credits or new memberships until reconnected. Keep commands idempotent so (3) stays possible.

### Concurrency rules

| Data | Rule |
| --- | --- |
| A score | Save carries the value last seen. Never silent last-write-wins |
| A lane spot | Unique in the database per squad. The second save is refused and told who has it |
| A bowler on a squad | Unique in the database per squad and bowler |
| Credit use, membership | Online, one transaction with the check-in |
| Entry, confirmed seeding, payouts, completion | Version number; refuse a stale save and show what changed |

This replaces lane locks, which today are read-then-insert and can be left behind.

## 10. Permissions

You said these will become fine-grained. Follow the Management Portal's approach: each area has one permission that opens it, each action checks its own, the API is the real gate, and anything not listed is refused.

| Permission (working name) | Covers | TD | Manager | Desk helper | Score helper |
| --- | --- | --- | --- | --- | --- |
| `Tournaments.OpenPortal` | Opens the portal's overview | x | x | x | x |
| `Tournaments.ManageSetup` | Setup, pattern assignment | x | x | | |
| `Tournaments.ManageReservations` | Reservations | x | x | x | |
| `Tournaments.CheckIn` | Check-in | x | x | x | |
| `Tournaments.AssignLanes` | Lanes, out of play, recaps | x | x | ? | |
| `Tournaments.ReverseCheckIn` | Delete / refund | x | x | | |
| `Tournaments.AssignTeams` | Entries, forfeits | x | x | ? | |
| `Tournaments.EnterScores` | Score entry | x | x | ? | x |
| `Tournaments.ImportScores` | Paste / repair | x | x | | |
| `Tournaments.ManageFinals` | Seeding, match play | x | x | | ? |
| `Tournaments.AssignCredits` | High out of money | x | x | | |
| `Tournaments.Complete` | Close out | x | x | | |
| `Tournaments.CorrectResults` | After completion | | x | | |
| `Tournaments.ViewReports` | Reports | x | x | | |
| `OilPatterns.Manage` | Library module | ? | x | | |

- **Do not add portal permissions to `TournamentManagementPermissions`.** `OilPatternRevealPolicy` shows an unrevealed pattern to anyone holding any permission in that list, so a score helper would see it.
- `?` marks a decision for you. Desk helper and score helper would be new roles.
- A score helper sees the overview and Scores only. The overview shows nothing private or financial.
- The desktop's one `SquadCheckIn` code covers reservations, check-in, lanes, locks, teams and deletes. Do not map it one to one.
- "No finance" for desk helpers cannot mean no money: check-in takes the entry fee. It can mean no reversals, no credits assigned and no financial reports.
- Consider limiting helper permissions to **a tournament** rather than site-wide. The website has no such concept today, so it is a design item.

## 11. Moving off nebamgmt-v3

Your plan: keep working in the desktop, send events to `/legacy` routes, let the website read `neba-fwk` and fill its own tables, build everything behind flags, then flip. It fits the architecture that exists. The points below are what it needs to be safe.

### Release 1 (v1.6.0): lane assignments and squad scores from v3

**Decided (D-22, D-31).** Squad scores are displayed too, from the finished batch, with no live update. The portal ships with the lane pattern as its first area (D-37). The lane flow:

1. v3 saves a reservation, check-in, move, delete or completion, then calls a `/legacy` route.
2. The route queues a job. The job reads the squad from v3's database and updates the website's tables.
3. After the commit, the website publishes to the tournament's SSE stream.
4. The tournament page refetches that squad's lane assignments.

What the code says this needs:

| Item | Why |
| --- | --- |
| One route per v3 entry point, unless all can send the same payload | `backdoor-feature` skill's rule. All of them can send `squadId`: delete and move know only the check-in ID, but load the check-in, which holds it. So one "squad check-ins changed" route fits |
| **`Registration` needs the position letter** | v3 stores `12A` (up to 4 characters). `registration.md` has only a lane number |
| `LegacyId` on Registration | Match rows on the next read; drop it at the end |
| Reservations | Undecided (Q-7) |
| Money | Undecided (Q-44) |
| **Fix problem 11 first** | A squad at 7 or 8 PM Eastern or later on the last day may never link, so it would show no lanes |
| An alert when a squad or bowler is not linked | Today score sync only logs a missing squad. Missing lanes would go unnoticed |
| Hide on Completed, Truncated, Cancelled | Truncate and cancel happen on the website, completion arrives from v3 |
| Completion must not read as "everyone left" | v3 deletes unpaid reservations when completing |
| Latency, replicas, cache | Section 9, rows 1 to 4. Measure before promising "live" |
| Tests against the production path | Two website replicas, a dropped stream, an event out of order, the same event twice |

Public squads are not shown on the site yet, so Release 1 also introduces showing squad times.

### The squad cut (v1.6.0)

v3's `Tournaments.CutRatio` (decimal 3,1, required) becomes a nullable squad cut ratio on the website.

- **The New Tournament job returns early for a tournament that is already linked** and only syncs squads, so re-sending does not bring the ratio. Existing tournaments need a one-time fill or a change there.
- Source of the rule: `Cuts/SquadCuts.cs` (`DetermineSquadQualifiers`) and `SquadScoreComparer`. Entries are score rows including forfeits; `floor(entries / ratio)`, at least 1; forfeits and bowlers qualified from an earlier squad are skipped; everyone at or above the cut total qualifies.
- **The comparer sorts by games bowled first**, then total, then each game high to low. The PO's order starts at total. They differ only for a bowler who did not finish. v3 is inconsistent there: the sort puts them last, but `Score >= cutScore` still qualifies them. On the website they are a separate group and cannot advance (D-49), so this is a deliberate difference from v3.
- `GamesPerSquad` must come over too, since it decides who did not finish. 2026 has both four and five game tournaments. Comparing with the most games anyone bowled is not safe if a squad is imported partway.
- In the 2026 singles files, 14 rows are short of games. Only two of them outscored any finisher, and each only one, near the bottom of the list. So the rule changes no squad cut in those files.
- Squad scores on the website exist for 2026: imported for the first part of the year, synced since. v3 deletes its own at completion, so checking against v3 for a completed tournament means running its cut code on the website's scores.

### What has to be mirrored that is not

| Desktop event | Hook (after commit) | Today |
| --- | --- | --- |
| Reservation or check-in added | `CheckInRepository.Add` (both overloads) | Only new bowler and membership events |
| Check-in deleted | `CheckInRepository.Delete` | Only membership deleted |
| Lane changed | `CheckInRepository.ChangeLaneAssignment` | Nothing |
| Teams assigned, forfeits | `AddTeams` / team repository | Nothing |
| Pattern or live URL changed | `UpdateOilPattern`, `UpdateLiveScoringUrl` | Nothing |
| Running settings (games, ratios, points, finals format) | Part of New Tournament | Sync reads only type, end date and squads |
| Credits and debits | Financial repositories | Nothing |
| Reservations removed at completion | `Tournament.Completed` | Nothing |

**Make the lane event "squad {id} changed", not "lane moved from A to B".** The website re-reads the whole squad and compares. Desktop sends are fire-and-forget background tasks, so they can arrive late, out of order or not at all; a re-read fixes itself on the next event. Process one squad at a time so two jobs cannot interleave, and add a slow periodic re-read while a squad is open.

**Public payload:** lane and name only. Not paid status, not membership. Decide whether unpaid reservations show.

### Which system may edit what

**Decided (D-12):** once the website can edit something, v3 no longer can. Its page is removed from v3. If the databases are kept in sync, the website writes its values to v3's database. Until v3 shuts down every tournament exists in both. After that new tournaments have no `LegacyId`, nothing depends on it, and the columns are dropped.

So ownership moves **one area at a time, for every tournament at once**, and no per-tournament marker is needed. That leaves a checklist for each area that moves.

**When an area moves**

1. Turn off v3's event and the website's sync job for that area **in the same release** that turns on editing. This is the step that matters: score sync replaces a whole squad, so one late event would undo website entries.
2. Let queued sync jobs for the area finish or delete them first. Have the `/legacy` route refuse the area afterward.
3. Remove the page from v3 **and raise its ClickOnce minimum version**, which already exists, so an old copy cannot still edit.
4. Switch between tournaments, never while one is being bowled.
5. Decide, for everything in v3 that still **reads** that data: write it back, or move the reader first. See below.

**Who still reads it**

| Area that moves | Still reading it from v3's database |
| --- | --- |
| Check-ins, teams, lanes | v3 score entry, cuts, seeding, completion (Baker), summary, eligible bowlers for stats entry |
| Scores | v3 cuts, projection, seeding, high out of money, completion (builds qualifying stats from them) |
| Memberships, credits, bowlers | v3 check-in; website season stats (bowlers, credits) |
| Match play and results | v3 completion; website result sync and season stats |
| Completion | v3 tournament lock; website season stats and awards |

Read down that table and the practical units are: **bowlers, memberships and credits** first, then **everything from check-in through completion together**, unless write-back is built in between. Write-back buys smaller steps and costs throwaway code.

**Write-back has a precedent.** #295 (address write-back) is the first use: a separate login holding column grants only. Each new table or column needs its grants listed in the ticket and run before deploy. Tournament data would be much wider than addresses, and would include inserts, so v3's generated IDs must come back to the website as `LegacyId`. Writing straight to the database fires none of v3's events, so nothing loops.

**Before the first tournament with no `LegacyId`:** replace every reader that filters or joins on it. The one that fails quietly is `GenerateSeasonStatsJob`: it deletes the season's stats and rebuilds them from tournaments with a `LegacyId` and bowlers with one, reading qualifying, match play, side cuts, credits and birth dates from v3's database. A new tournament or bowler would be missing with no error. Season completion and awards depend on those stats.

### There is no way back by default

Once an area moves with no write-back, returning to v3 mid-tournament means re-keying. Minimum fallback: a printable and exportable squad list and score sheet at any moment.

### What must exist before the flip

Check-in is the keystone because it reaches furthest. Flipping it alone would split credits and memberships over two databases.

| To flip | The website also needs |
| --- | --- |
| Check-in | Registration, Entry, bowler create/edit, membership purchase and renewal, **credits and debits**, tasks, age and eligibility rules |
| Scores | Registration, stored lane movement, live pages |
| Finals | Cuts for every type, side cuts, seeding, roll-offs. Match play comes later (D-23) |
| Close out | Payouts, points, results from match play, high out of money credits, season stats from website tables |
| 1099 | Winnings and taxable credits on the website |

`GenerateSeasonStatsJob` and results still read the desktop database, so they must move no later than close-out.

### Proving it before flipping

Because the website will hold mirrored check-ins and scores, it can **calculate cuts and results beside the desktop** for real tournaments and report differences. Past tournaments work as test data too. This is the best protection for the cut rules, which are the riskiest port. The cut code has several open TODOs and special cases.

### Two traps while both run

1. **Squads must not be editable on the website yet.** If staff add a squad there, the sync tries to add the desktop's squad at the same time, the domain refuses the duplicate, and the desktop squad never gets its link. Its scores would then be skipped **(inferred)**. Let squads move with D-12 (edit on the website, gone from v3, written back), or teach the sync to adopt a squad with the same time.
2. **Score sync replaces the whole squad.** Any score, DNF or correction made on the website is lost at the next sync. Protection: the checklist above.

## 12. Suggested order of work

Steps 1 to 6 are useful by themselves. Steps 7 to 9 move together unless write-back is built (section 11). Building them behind flags can still be spread over releases.

| Step | Contents | Behind |
| --- | --- | --- |
| 0 | Settle section 14's v1.6.0 questions. Spikes: WebAssembly page saving through the website server; `NOTIFY` fan-out | |
| 1 | Pattern library module (independent; any time after #293) | Management Portal |
| 2 | **v1.6.0 (D-31):** registrations and live lane assignments mirrored from v3, public squad times, squad scores without live update, and the portal frame (make #293's frame reusable) with the lane pattern as its first area | Flag |
| 3 | After v1.6.0: portal Setup, Prize fund 1.0, Reports (summary; lineage and TD reports when the files arrive). A setting v3 still edits shows read only | Flag |
| 4 | Standings, and live update for squad scores, on the same stream | Flag |
| 5 | Cuts and seeding calculated beside the desktop, differences reported | Staff only |
| 6 | Bowlers, memberships, credits in the Management Portal | Flag |
| 7 | Squad page: mockups both ways, then check-in, lanes, teams, recaps | Flag, then D-12 checklist |
| 8 | Score entry with the four seams in section 9. Offline follows as its own feature | Flag, then D-12 checklist |
| 9 | Finals, points, close out, stats from website tables. Match play and results when ready (D-23) | Flag, then D-12 checklist |
| 10 | Every `LegacyId` reader replaced (section 11). Shut down v3; drop the `LegacyId` columns; remove `/legacy` and sync jobs | |

Step 2 gives bowlers something first and proves the live pattern that scores will reuse, as you described. Step 3 can go earlier if the TD's reports matter more.

## 13. Problems found along the way

Found 2026-12-01. Not part of the portal decision, but each should be fixed or knowingly not ported. Track fixes as issues, not here.

**nebamgmt-v3**

| # | Problem | Where |
| --- | --- | --- |
| 1 | Entries to next tier is wrong at up to 6 x ratio: it counts to past the 12 tier instead of past the 4 or 6 tier | `Cuts/MatchPlay/MatchPlayFinalistsBase.cs` |
| 2 | Credit expiration for a **December** tournament is December 31 of the same year, not the next. The year is taken before the month rolls over | `Scores/AddHighGameOutOfMoneyCreditsBO.cs` |
| 3 | Opening **Summary** sends the scores email and writes a backup file every time, because it calls the conversion meant for completion | `TournamentRepository.Summary` / `ConvertToStats` |
| 4 | Saving scores removes existing rows for a bowler whose new scores fail validation; saving with none valid throws | `AddQualifyingScoresBO`, `QualifyingScoreRepository.Add` |
| 5 | Lanes out of play live in one computer's memory. Other computers do not see them and a restart loses them | `LanesOutOfPlayForm`, `CacheProvider` |
| 6 | Amount paid is not stored on a check-in, so cash collected cannot be reported or audited afterward | `CheckIn` entity |
| 7 | High out of money can be assigned twice; only the button in the open window is disabled | `HighOutOfMoneyPresenter` |
| 8 | Singles notifies the website before the $600 check; team does it in the other order | `CompleteTournamentBO` for each |
| 9 | Pattern and live URL edits use the Add Tournament permission | `UpdateOilPatternBO`, `UpdateLiveScoringUrlBO` |

**neba-website**

| # | Problem | Where |
| --- | --- | --- |
| 10 | Changing a tournament's pattern **adds** the new one and keeps the old. Nothing removes a pattern | `EditTournamentCommandHandler` |
| 11 | Squad date range is checked in UTC, so a squad at 8 PM Eastern (EDT) or 7 PM (EST) on the last day is refused and logged only **(inferred)** | `Tournament.ValidateSquadDateInRange` |
| 12 | Changing tournament dates does not check existing squads | `Tournament.Update` |
| 13 | If a score sync job runs or retries after completion deleted the desktop scores, it replaces the website's scores with nothing **(inferred)**. The manual resend is guarded; the job is not | `SyncSquadScoresSyncJob` |

Number 13 is worth fixing now: those deleted rows may be the only game-by-game copy besides the email and local backup.

## 14. Open questions

### For the v1.6.0 tickets

Each is carried in the ticket that needs it.

| # | Question | Ticket |
| --- | --- | --- |
| Q-7 | Do reservations come to the website, and who sees them? A list before the tournament may have value | T2 |
| Q-38 | Confirm the target: 10 seconds or less from saving in v3 | T3 |
| Q-48 | Pattern: one or several, changes after reveal, v3's pattern screen, Truncate | T6 |
| Q-44 | Is money captured with a registration now or later? | T2 |
| Q-45 | Teams come over after v1.6.0 (D-43). When, and how does that fit the new team check-in? | Later |
| Q-46 | Is "check-in" called Registration for staff too? | T2 |
| Q-47 | Squad scores: does a bowler who did not finish count as an entry; where at large and side cuts will sit | T4 |
| Q-51 | Recording "did not finish" on a registration when scores sync | T2 |
| Q-52 | **Guaranteed finals spots:** where to store them. Masters always 16. ToC at least 16 finalists, with the normal squad cut. Invitational: the top bowlers in points at the time are guaranteed. **The PO says top 8; v3's code has 24 finalists, seeds them from 17, and its comment says top 16.** Confirm which is current | Finals |

### Follow-ups, not blocking

| # | Question |
| --- | --- |
| Q-6 | Review the TD's Excel files when they arrive (D-29) |
| Q-8 | A public-name opt-out, and whether youth names should show (D-25) |
| Q-42 | The points pattern, written down |
| Q-50 | **Baker scores:** how to store them for Baker qualifying and for Baker finals in team events, 2026 forward. v3 keeps neither. The scores are kept in separate Google Sheets; the PO imports them with a LINQPad script once storage exists |

### Before check-in and lanes

| # | Question |
| --- | --- |
| Q-11 | One page or two, from mockups of both |
| Q-12 | Check-in modal flow |
| Q-13 | How reservations work, and whether a third-party feed is real and near |
| Q-49 | Letters for six to a pair. Options in section 7. Not needed while v3 assigns letters |
| Q-14 | How does a team check in? Options in section 7. Who may break or change a team? |
| Q-15 | How is payment taken, and are amount and method recorded? Refund rules? |
| Q-16 | May Invitational bowlers below three results be checked in, as v3 allows? |
| Q-17 | Does a helper's permission cover every tournament or one? |
| Q-18 | Write back to v3 or move check-in through completion together? |

### Before score entry and offline

| # | Question |
| --- | --- |
| Q-19 | What marks a game or squad's scores as verified and closed? |
| Q-20 | Who may settle a conflict, and who may change a score after the squad closes? |
| Q-21 | May a score be entered for a bowler with no lane, or one moved after a breakdown? |
| Q-22 | How long may a device stay offline and signed in? Shared or personal devices? |
| Q-23 | Does the Google Sheet stay as a fallback, and which copy is right if both are used? |

### Before finals, close out and reports

| # | Question |
| --- | --- |
| Q-24 | Are ratios, entry points and finals tiers set per tournament, or fixed by type and season? If fixed, they are rules and not fields |
| Q-25 | Prize fund: by place, side cut, or both? Who sets it, and when? How do ties and added money work? |
| Q-26 | Do the $75 / 5 point high qualifier bonus, the ball for first out and the $50 high game credit stay fixed? |
| Q-27 | Is the projected cut public? |
| Q-28 | Later (D-23): how are match play, double elimination (Masters), round robin (Invitational), Baker and step ladder modeled? |
| Q-29 | What may be corrected after completion, by whom, and do results, stats, Series and 1099 totals follow? |
| Q-30 | Lineage: definition, who records it, what the center is sent, and a name that does not clash |
| Q-31 | Does "bracket - side cut management" mean the Senior / Women side cuts, or money side pots and brackets? |
| Q-32 | Who sets the pattern and reveal time: TD, manager, or either? |

### Any time

| # | Question |
| --- | --- |
| Q-34 | How long are check-ins, payments and lane assignments kept? |
| Q-35 | Is a training or demo tournament needed so helpers can practice? v3 has a Demo build |

## 15. Decision log

PO = product owner. *Proposed* decisions are recommendations nobody has confirmed.

| # | Date | Decision | Status |
| --- | --- | --- | --- |
| D-1 | 2026-12-01 | Run tournaments from one module in the Management Portal | Superseded by D-2 |
| D-2 | 2026-12-01 | A separate Tournament Portal, in the same website, on the Management Portal's frame. #293 does not change (section 1) | Accepted direction. PO asked for this document to guide its creation |
| D-3 | 2026-12-01 | Announcing is the public site, running one tournament is the Tournament Portal, across tournaments or people is the Management Portal | Accepted with D-2 |
| D-4 | 2026-12-01 | Entry is a link on the public tournament page, "Open in Tournament Portal", shown by permission | PO |
| D-5 | 2026-12-01 | Creating a tournament stays on the public site with today's fields. The other v3 fields are set later in the portal | PO idea, agreed |
| D-6 | 2026-12-01 | Lane pattern library is a Management Portal module. Assigning the pattern and reveal time moves to the portal | PO idea, agreed |
| D-7 | 2026-12-01 | Bowlers see lane assignments live. First mirrored from v3, later from the portal | PO |
| D-8 | 2026-12-01 | Lane assignments stop showing when a tournament is Completed, Truncated or Cancelled | PO |
| D-9 | 2026-12-01 | Scores are loaded in batch from the Google Sheet until entry is on the website. Then the public sees them live | PO |
| D-10 | 2026-12-01 | Score entry was first proposed on the public scores page | Superseded by D-11 |
| D-11 | 2026-12-01 | Score entry is in the portal; public scores are read only | PO |
| D-12 | 2026-12-01 | Once the website can edit something, v3 cannot. v3's page is removed; its database may be updated from the website. No per-tournament ownership marker | PO. Replaces a proposed `LegacyId` guard, which would have blocked website edits, since every tournament has a `LegacyId` while v3 runs |
| D-13 | 2026-12-01 | Check-in and lanes as two screens | Superseded by D-14 |
| D-14 | 2026-12-01 | Check-in and lanes on one page: Tournament Director's drag and drop, an unassigned list, and a modal to create a check-in with an optional lane. Mock up both ways before building | PO, subject to design (Q-11) |
| D-15 | 2026-12-01 | Offline is its own feature. Score entry needs it most; check-in is at the desk | PO |
| D-16 | 2026-12-01 | Score entry starts with the four seams in section 9 so offline can be added later | Proposed |
| D-17 | 2026-12-01 | One SSE stream per squad from the API; saves over HTTP; no custom WebSocket; WebAssembly only for score entry | Superseded by D-30 |
| D-18 | 2026-12-01 | Build on the website behind feature flags while v3 feeds it through `/legacy`, then switch | PO |
| D-19 | 2026-12-01 | Permissions become fine-grained as work moves to the website | PO. The list in section 10 is proposed |
| D-20 | 2026-12-01 | Website routes: `/tournaments/{id}/portal`. Replaces the proposed `/tournament-portal` | PO |
| D-21 | 2026-12-01 | API routes follow REST practice and do not mention the portal | PO |
| D-22 | 2026-12-01 | Release 1 is lane assignments mirrored from v3: legacy route, website tables, SSE to the tournament page | PO |
| D-23 | 2026-12-01 | Match play is not needed now. Results keep coming from the legacy backfill until match play and its records move | PO |
| D-24 | 2026-12-01 | Points and prize fund can be portal features. Prize fund 1.0 only sets amounts | PO. Reconciling with v3's row is proposed |
| D-25 | 2026-12-01 | Youth names show, as today. No opt-out exists; a follow-up may add one | PO (current behavior, not an endorsement) |
| D-26 | 2026-12-01 | Deploy on a tournament day only for an emergency hotfix | PO. A rule, with no technical block |
| D-27 | 2026-12-01 | An outage plan is a general question for the whole system, outside the portal | PO. v3 depends on Azure too; a region outage was once handled by moving regions for the day |
| D-28 | 2026-12-01 | The Management Portal rule is reworded to match section 2 | PO |
| D-29 | 2026-12-01 | TD's Excel reports are incorporated when the portal tickets are written | PO |
| D-30 | 2026-12-01 | SSE for the public. WebSocket (SignalR) for people entering scores, for notices and presence; saves over HTTP. WebAssembly only for score entry | SSE: PO. WebSocket: PO's preference, adopted. HTTP saves and WebAssembly: proposed |
| D-31 | 2026-12-01 | The portal starts in v1.6.0: a parent ticket with sub-issues, as v1.5.0 did for Management. It includes bringing over registrations with lane assignments, and displaying squad scores with no SSE | PO. Extends D-22 |
| D-32 | 2026-12-01 | Earlier squads' lanes stay until the tournament ends. Name and lane only for now; side cut marks come when the website does advancement | PO |
| D-33 | 2026-12-01 | A lane shows publicly as soon as it is assigned. In the portal, dropping on a pair picks the letter from the max per pair, as in Tournament Director | PO. Lettering rules differ (section 7) |
| D-34 | 2026-12-01 | The real Registration model is built, not a temporary table. "Check-in" may be renamed Registration | PO |
| D-35 | 2026-12-01 | Problem 11 is fixed in v1.6.0. The feature flag can hide lanes mid-event, enforced in the API | PO |
| D-36 | 2026-12-01 | After the sync job saves, it pushes the event so connected pages update at once | PO. Wait before the job starts is fixed with Hangfire long polling (proposed, section 9) |
| D-37 | 2026-12-01 | The portal ships in v1.6.0 with the functions that belong in it as if it had always existed. First: the actual lane pattern and its reveal time. Pattern categories stay on create and edit. Prize fund is in the portal, but later than v1.6.0 | PO. Settles Q-43, refines D-6 and D-24 |
| D-38 | 2026-12-01 | Spot letters by max per pair: 2 is A-B; 3 to 5 fill A-C-B-D-E with E on the right lane; 6 adds F, with E on the left and F on the right. Baker is A to E and AA to EE. For lanes assigned on the website | PO. Refines D-33. **The six case is superseded by D-40** |
| D-39 | 2026-12-01 | Team check-in should change from v3's derive-from-lanes | PO. How is open (Q-14) |
| D-40 | 2026-12-01 | Letters for six to a pair are a follow-up for when the website assigns letters (Q-49). Max 2 is one bowler on each lane | PO |
| D-41 | 2026-12-01 | Pattern and saved categories may disagree. Where a viewer may see the pattern, the display is built from the pattern, whatever the tournament row says. Otherwise the saved categories show | PO. The second sentence's limit to viewers who may see it is from keeping the reveal secret |
| D-42 | 2026-12-01 | Only people permitted to set the pattern see it before the reveal, and they see it on the public page as today | PO. Today any tournament management permission is enough |
| D-43 | 2026-12-01 | Team events show lane assignments like singles in v1.6.0. No teams come over | PO |
| D-44 | 2026-12-01 | Squad scores show for Singles, Non-Champions, Tournament of Champions and Senior / Women, for every tournament that has them. Doubles and trios wait for teams | PO |
| D-45 | 2026-12-01 | Squad score order: total, then high game, then next high game, and so on | PO |
| D-46 | 2026-12-01 | v3's squad cut ratio comes over in v1.6.0 and squad cut lines show | PO |
| D-47 | 2026-12-01 | Baker scores need their own storage, shared by Baker finals, for 2026 forward. 2019 to 2025 have only win or loss | PO. Design open (Q-50) |
| D-48 | 2026-12-01 | Squad scores show for Senior, Women and Senior / Women, though only the combined type is run today. Cancelled tournaments hide squad scores; Truncated show them. Youth has no scores. Masters and Invitational wait. ToC shows scores and the normal squad cut line | PO. Refines D-44 |
| D-49 | 2026-12-01 | A bowler without every game did not finish and cannot advance. Until a registration records it, the API returns them as a separate group | PO. Recording it is open (Q-51) |
| D-50 | 2026-12-01 | While a tournament is still to finish, the page says at large and side cuts are not shown yet. Past tournaments do not. A tab for them is the likely later design | PO |
| D-51 | 2026-12-01 | Baker scores for 2026 forward are in separate Google Sheets. The PO imports them with a LINQPad script when the time comes | PO. Refines D-47 |
