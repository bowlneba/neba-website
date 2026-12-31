# Tournament Portal

The guide for the Tournament Portal across its releases. It says what belongs in the portal, what is decided, and what is still open. It is not an implementation plan: each ticket gets its own plan and links here. Keep this folder when a release merges to `main`.

| | |
| --- | --- |
| Started | 2026-12-01 |
| Last revised | 2026-12-30 |
| Status | The frame, access rules and danger zone are built (#306). The rest is design |
| Next | v1.6.0, in #305 and its sub-issues |

**Words used here**

- **Management software:** the desktop program NEBA runs tournaments with today. The portal takes its work over, one area at a time, until it can be shut down.
- **PO:** the product owner.
- **Staff:** anyone signed in with a permission that lets them do tournament work.
- **Decided** is settled in the decision log. **Proposed** is a recommendation nobody has confirmed. **Open** has no answer yet, and its question number is given.
- Other terms are in the [ubiquitous language](../../ubiquitous-language.md).

## How to change this document

- **The decision log wins** when another section disagrees with it. Fix the other section.
- Add a decision with the next number and its date.
- To change a decision, add a new one and mark the old one *Superseded by D-n*. Never reuse a number or delete a row.
- When an open question is settled, add the decision and remove the question. Never reuse its number. A number missing from the lists below has been settled.
- This repository is public. Leave out personal data, security detail and how the management software is built.

## What belongs where

Decided (D-3, D-28). Ask in order and stop at the first yes:

| # | Question | Goes to |
| --- | --- | --- |
| 1 | Does it cover many tournaments, or people outside a tournament? | Management Portal |
| 2 | Is it part of running the event: its setup, check-in, lanes, scores, finals, closing out? | Tournament Portal |
| 3 | Does it describe the tournament to bowlers? | Public page, edited there by permission |

- **Rule of thumb: if it can be done without a tournament ID, it does not belong in the Tournament Portal** (D-61). 1099s cover every tournament. Adding a bowler could happen at a tournament's desk, but it can be done without one, so it belongs in the Management Portal, and the portal may link to it.
- **Public pages show running data and never change it.** A lane assignment or a score is one fact with two views: staff change it in the portal, and bowlers see it on the public page.
- Content that bowlers read, such as a name, date, logo or sponsor, is still edited on the public page (D-5). Hall of Fame photos stay on theirs, and editing a Series may move to the Management Portal later (D-58).
- **The same action never lives in both places.**
- Scores are entered in the portal too, so the rule needs no exception (D-11).

Where the main pieces go. What is not in the decision log is proposed.

| Piece | Place |
| --- | --- |
| Create or edit a tournament; sponsors, logo, added money | Public site |
| Squad dates, times and largest size | Public site, on edit, once squads are managed on the website |
| Pattern length and ratio categories | Public site, on create and edit (D-37) |
| Actual lane pattern and its reveal time | Tournament Portal (D-37) |
| Library of lane patterns | Management Portal (D-6) |
| Running settings: games, ratios, points for entering, finals format | Tournament Portal |
| Reservations, check-in, lanes, teams, recap sheets | Tournament Portal |
| Entering, importing and correcting scores | Tournament Portal (D-11) |
| Lane assignments, scores and standings as bowlers see them | Public site, read only |
| Cuts, seeding, roll call, high out of money | Tournament Portal |
| Prize fund and points | Tournament Portal (D-24) |
| Completing, truncating, cancelling or deleting a tournament, and corrections afterward | Tournament Portal (D-85 for truncating, cancelling and deleting) |
| Reports on one tournament | Tournament Portal (#316 to #320) |
| Lineage rate, trophy donation, added money received, expense overrides | Tournament Portal (D-60, D-70) |
| Tournament artifacts: reports and uploaded files | Tournament Portal; public ones also on the public page (D-62) |
| Expense amounts per entry for the season | Management Portal (D-70) |
| Bowler fines: giving, changing, deleting, waiving, and payment at a tournament | Tournament Portal (D-76, D-81) |
| The list of fines, bowler fines for a year, and payment between tournaments | Management Portal (D-75, D-76) |
| Bowlers, memberships, credits outside a tournament, tax forms | Management Portal |

### Why a separate portal

Decided (D-2), instead of one module in the Management Portal (D-1). It is a second area of the same website and API, with the same sign-in, on the frame built for the [Management Portal](../../architecture/management-portal.md) in #293. It is not a separate application or a copy of the frame.

| Point | Why separate |
| --- | --- |
| Purpose | The Management Portal holds records and compliance work across many items. Running one event is neither |
| Sidebar | The Management Portal's lists modules. This one lists the areas of one tournament |
| Permissions | One permission opens a Management module. Here each area needs its own, so that someone who enters scores sees nothing else |
| Who uses it | Desk and score helpers do not belong among personal and tax records |
| Device | A tablet at the desk and a phone on the lanes, instead of dense pages on a desktop |
| Offline | Score entry needs its own rules for keeping data on a device |
| Home | What this tournament still needs, instead of waiting work across modules |

The cost is that the frame must first be made reusable, and that managers use two portals.

## Routes

### Website

The address is decided (D-20), and so is the way in: an "Open in Tournament Portal" link on the tournament's public page, shown by permission (D-4). The areas below it are proposed, except the lane pattern (D-37).

```text
/tournaments/{id}                    public page, with lane assignments and the link to the portal

/tournaments/{id}/portal             overview: what is set up, what is missing, which squad is next; truncate, cancel, delete
  /lane-pattern                      actual pattern and its reveal
  /setup                             running settings
  /squads/{squadId}                  check-in and lanes, recap sheets
  /squads/{squadId}/scores           score entry and import
  /finals                            cuts, projection, roll call, seeding, high out of money
  /prize-fund                        amounts
  /close-out                         points, checklist, complete
  /fines                             fines given or paid here, and unpaid fines of bowlers registered
  /reports                           reports on this tournament
```

There is no page that lists portals. The portal always shows a way back to the tournament's public page.

### API

Decided (D-21): routes follow REST practice and the website's [API conventions](../../architecture/backend.md), and do not mention the portal. **The routes below are only illustrations.** Each ticket settles its own.

| Purpose | Route |
| --- | --- |
| Public lane assignments | `GET /tournaments/{id}/squads/{squadId}/lane-assignments` |
| Public stream of changes | `GET /tournaments/{id}/events` |
| Registrations, for staff | `GET`, `POST /tournaments/{id}/squads/{squadId}/registrations` |
| Change or remove a registration | `PUT`, `DELETE .../registrations/{registrationId}` |
| Assign or clear a lane | `PUT`, `DELETE .../registrations/{registrationId}/lane-assignment` |
| One score | `PUT`, `DELETE /tournaments/{id}/squads/{squadId}/scores/{bowlerId}/{game}` |
| Prize fund | `GET`, `PUT /tournaments/{id}/prize-fund` |
| Lane pattern library | `/oil-patterns` |

Proposed: what the public reads and what staff read are separate resources.

## Direction

### Check-in and lanes

| Point | Status |
| --- | --- |
| Check-in and lanes are one page: lane pairs with drag and drop, a list of bowlers with no lane, and a window to create a check-in, with or without a lane | Decided, subject to design (D-14) |
| Mock up one page and two pages before building, and compare them | Decided (D-14). The result is open (Q-11) |
| What the check-in window asks for, and in what order | Open (Q-12) |
| How reservations work, and whether they come from a third party | Open (Q-13) |
| How payment and refunds are recorded | Open (Q-15) |
| A lane shows to the public as soon as it is assigned | Decided (D-33) |
| The public sees name and lane only, and lanes go away when the tournament is Completed, Truncated or Cancelled | Decided (D-8, D-32) |
| A spot on a lane holds one bowler, and a bowler has one place in a squad. The second save is refused and told why | Proposed |

Proposed: compare the mockups with the same three tasks: check in a walk-up and place them, check in a group of three, and move a bowler when a pair breaks down. Try them on a tablet and a phone, with a full squad and with two people working at once.

The [tournament day page](../management-portal/dash-tournament-day.html) in the Management Portal's design folder is an idea for the overview.

### Team check-in

Decided: the website does not keep working teams out from lane order (D-39). How a team checks in instead is open (Q-14).

| Option | How it works | For | Against |
| --- | --- | --- | --- |
| A. As today | Check in bowlers one by one, and work teams out from their lanes later | Familiar | A wrong lane makes a wrong team, and a forfeit is found late |
| B. Team first | Check in the whole team, each bowler with their own payment | The team, a re-entry and a forfeit are known at the desk, and the team moves as one | Needs a path for a partner who is late or unknown |
| C. Bowler first | Check in a bowler, then add them to a team or mark that they need a partner | Handles late partners | More steps, and unfinished teams to chase |

Proposed: start from B and allow an incomplete team. The team is the Entry in the [registration plan](../../plans/registration.md), and each bowler keeps their own Registration, so "2 of 3 paid" is an ordinary state.

To discuss: one person paying for everyone; a team with an open place at squad time; a partner swap before and after bowling; undoing a forfeit (#81); a re-entry by the same team; Baker substitutes; team eligibility.

### Spot letters

Decided (D-38) for when lanes are assigned on the website. v1.6.0 does not use it: the management software's letters are kept as sent. The odd lane is the left lane and the even lane is the right. When staff drop a bowler on a pair, the letter comes from the most bowlers the pair can hold (D-33).

| Most per pair | Fill order | Left (odd) | Right (even) |
| --- | --- | --- | --- |
| 2 | A, B | A | B |
| 3 | A, C, B | A B | C |
| 4 | A, C, B, D | A B | C D |
| 5 | A, C, B, D, E | A B | C D E |
| 6 | Open (Q-49) | | |
| Baker | Whole team | A B C D E | AA BB CC DD EE |

**Six to a pair** is open (D-40, Q-49). A bowler gets their letter before anyone knows whether the pair ends with 5 or 6.

| Option | A pair of 5 | A pair of 6 |
| --- | --- | --- |
| 1. As first decided | A B E / C D | A B E / C D F |
| 2. As the management software does | A B C / D E | A B C / D E F |
| 3. The sixth goes left | A B / C D E | A B F / C D E |

To settle at design: what happens to bowlers already placed if the most per pair changes, and which letters partners take in doubles and trios.

### Live updates

| Point | Status |
| --- | --- |
| Bowlers see lane assignments live, first from the management software and later from the portal | Decided (D-7) |
| The public gets changes through server-sent events (SSE), one way. The web server reads the API's stream and updates its open pages; the browser does not read it ([ADR-0013](../../adr/0013-live-updates.md)) | Decided (D-30); the browser's part superseded 2026-12-23 (#310) |
| As soon as an update is saved, every connected page is told | Decided (D-36) |
| People entering scores use a WebSocket (SignalR), for notices and for who is working where | Decided (D-30), the PO's preference |
| Saves go over plain HTTP, even from the score entry page | Proposed (D-30) |
| How score entry gets its notices is open (#368's Q11). Tournament Director does it with one HTTP save for each score and a one-way stream, with no WebSocket | Open |
| One stream for each tournament. Squads run one at a time, so it needs no more | Built (#310) |
| A message says that something changed, never what. The page then asks again | Built (#310) |
| A page that reconnects asks again, and checks now and then in case it missed a message | Built (#310) |
| A live change never overwrites what someone is typing | Proposed |
| Squad scores do not update live in v1.6.0 | Decided (D-31) |
| Feature flags can hide lane assignments during an event, enforced in the API | Superseded 2026-12-23 (#310): no switch. Taking the list down takes a deploy |

### Offline

Offline is its own feature (D-15, decided). Score entry needs it most. Check-in happens at a desk.

Proposed (D-16): score entry starts with four parts, so that offline can be added without rewriting it.

1. The score entry page runs in the browser (WebAssembly). This is the part that cannot be added later.
2. A save is one score, with the value the person saw before changing it and an ID for the save.
3. A save sent twice counts once, and the value the person saw is compared with the value stored.
4. The page sends every save through one queue. At first the queue only retries. The offline feature makes it last on the device.

Proposed, for several people entering scores while some are offline:

| While offline | On reconnecting |
| --- | --- |
| Different bowlers or games | Both save |
| The same score, the same value | Saved once |
| The same score, different values | Both show, with who and when, and a person picks from the paper recap |
| A bowler's lane changed | No conflict. A score belongs to the bowler and the game |
| A bowler was removed or did not finish | Held for review |
| The squad or tournament was completed | Held for review, never dropped and never applied without anyone knowing |

Proposed, for check-in, in order: a hotspot; then retrying, with a printed list; and only if those fail, one device that holds the squad's desk while offline, with no new memberships until it reconnects.

Open: Q-19 to Q-23.

### Permissions

Decided: permissions become fine-grained as work moves to the website (D-19). Only people who may set the lane pattern see it before the reveal (D-42). That has its own permission, held by Tournament Directors and Webmasters (D-52), and Admins hold every permission. The length and ratio categories always show (D-55). Each feature's ticket settles whether it needs a new permission or can use an existing one, and a new one is the default (D-53).

Proposed: each area has one permission that opens it, each action checks its own, the API is the real gate, and anything not listed is refused. This is how the Management Portal works. Names, and who holds each one, are open (#306's Q1).

| What it covers | Tournament Director | Manager | Desk helper | Score helper |
| --- | --- | --- | --- | --- |
| Opening the portal's overview | Yes | Yes | Yes | Yes |
| Lane pattern (decided, D-52; Webmaster too) | Yes | | | |
| Setup | Yes | Yes | | |
| Reservations | Yes | Yes | Yes | |
| Check-in | Yes | Yes | Yes | |
| Lanes and recap sheets | Yes | Yes | Open | |
| Removing a check-in or refunding it | Yes | Yes | | |
| Teams and forfeits | Yes | Yes | Open | |
| Entering scores | Yes | Yes | Open | Yes |
| Importing or repairing scores | Yes | Yes | | |
| Finals | Yes | Yes | | Open |
| Closing out | Yes | Yes | | |
| Corrections after completion | | Yes | | |
| Reports and money: lineage, financial report, prize list, USBC (decided, D-71; Admin and Webmaster too) | Yes | Yes | | |
| Lane pattern library (Management Portal) | Open | Yes | | |
| Fines, one permission for each action (decided, D-80; Admin and Webmaster too) | Yes | Yes | | |

- Desk helper and score helper would be new roles.
- A score helper sees the overview and the scores area only. The overview shows nothing private or financial.
- A desk helper takes the entry fee, so "no finance" cannot mean no money. It can mean no reversals and no financial reports.
- A permission covers every tournament (decided, D-84).

### Working beside the management software

- The website is built behind feature flags while the management software feeds it, then switched (D-18, decided).
- **Once the website can edit something, the management software cannot** (D-12, decided). This happens one area at a time, for every tournament at once.
- Match play is not needed now. Results keep coming from the management software until match play and its records move (D-23, decided).
- An area switches between tournaments, never while one is being bowled (proposed).
- Before an area switches, the website works out cuts and seeding beside the management software for real tournaments, and reports where they differ (proposed).

### How the management software works out finals

What the released management software does, checked 2026-12-28 for #315. The website can later work these out itself and compare. The squad cut ratio and the finals ratio are set on each tournament. Teams count as one entry.

**It does not record finals as matches.** It works out who qualifies, their seeds and the number of byes, and
prints a roll call list. Staff draw the bracket and pick lanes outside it: the list has a blank lane column. After
finals, staff enter each bowler's round, score and result. No pairing, lane or seed is stored.

**Number of finalists.** Entries are the bowlers who have bowled. Before the last squad bowls, the projection for
Standard and Non-Champions tournaments also counts paid check-ins. Final seeding does not. The field is the
smallest of 4, 6, 8, 12, 16, 24, 32, 40, 48, 56 or 64 that is at least entries ÷ finals ratio, and at most 64.

| Tournament | Field |
| --- | --- |
| Women | At least 8 |
| Tournament of Champions | At least 16 |
| Masters | 16 |
| Invitational | 24 |

**Squad cut.** Each squad in date order: squad entries ÷ squad ratio, rounded down, at least 1. Bowlers who already
qualified are skipped. Everyone tied at the cut score qualifies.

**Side cuts.** Places are eligible entries ÷ the side cut ratio, rounded down (7 from 2026, 6 for 2023 to 2025).
In Standard and Non-Champions tournaments, eligible bowlers who made a squad cut fill those places first and the
rest go by best score. In every other type the places go by score alone, squad qualifiers included.

| Tournament | Side cuts |
| --- | --- |
| Standard and Non-Champions | Senior (50 and over), Super Senior (60 and over), Women; none guaranteed |
| Tournament of Champions | The same, with at least one Senior place |
| Senior, and Senior / Women | Super Senior, Women |
| Women | Senior, Super Senior |
| Youth | Women |
| Masters and Invitational | One combined cut for Women and Seniors, ratio 6 |

Where a tournament has a Women side cut with qualifiers, those women leave the senior cuts. A bowler 60 and over
leaves the Senior cut when the Super Senior cut has a place.

**At large.** The field, less squad qualifiers, less side cut qualifiers who missed the squad cut, less places held
for squads still to bowl (worked out from check-ins). Side cut bowlers therefore **take** at-large places. At least
one at-large place is always given.

**Cash places.** (Entries − 64 × finals ratio) ÷ finals ratio, rounded down, plus one for each side cut bowler who
missed the squad cut and scored below the at-large cut. They go to the next highest scores. The Masters and
Invitational count from their own field, 16 and 24, instead of 64.

**Seeding.**

- The leader of each squad is seeded first, best first.
- Everyone else who qualified follows, ordered by games bowled, total, high game, then the next best games.
- Invitational seed numbers start at 17. In the Masters, the combined side cut adds nobody to the list.
- No screen re-seeds the list when a bowler misses roll call. Staff handle it outside the Software.

**Byes** go to the top seeds: 6 finalists take 2 byes; 12 take 4; 24 and 56 take 8; 40 take 24; 48 take 16; 8, 16,
32 and 64 take none. The Invitational has none. A field of 4 has no entry in the bye table, so seeding it fails.

**Roll-offs.** A tie for the last at-large or side cut place is marked as a roll-off on the list, sharing a seed.
The result is not recorded. A tied match in finals is recorded only as who won.

**Forfeits.** Finals have no forfeit field. Staff enter a score of 1, which the website reads as a forfeit (#315).

**Against the 2027 rules** (Rules 500 to 503). The released Software does **not** follow them: it uses the field
sizes above rather than entries ÷ 5, and side cut bowlers take at-large places rather than being added on top. A
change for 2027, ready to ship with website v1.5.0, takes entries ÷ finals ratio rounded down for Standard and Non-Champions
tournaments, team tournaments among them; other types keep the sizes above. It adds side cut bowlers on top, caps the bracket at 64 and
pays those left out. It also has a tournament option to round the field up to an even number, which the rules do
not mention, and it still guarantees a Senior place in the Tournament of Champions.

## v1.6.0

| Ticket | What it does |
| --- | --- |
| #305 | Parent |
| #306 | The portal's layout, navigation and access |
| #307 | The lane pattern, the portal's first area |
| #308 | Evening squads on a tournament's last day |
| #309 | Registrations and lane assignments from the management software |
| #310 | Live lane assignments on the tournament page |
| #311 | Squad scores and cut lines on the tournament page |
| #313 | Tournament artifacts: reports and uploaded files, public or staff only |
| #315 | Finalists and match play from the management software, read only |
| #316 | Lineage statement for the center |
| #317 | Prize and award list |
| #318 | Tournament financial report (depends on fines, #321) |
| #319 | USBC wrap-up |
| #320 | Cut sheet and match play bracket |
| #321 | Fines |

**Included:** the portal and its first area, the lane pattern and its reveal; registrations and lane assignments from the management software; live lane assignments for every format, with no team grouping; squad scores and squad cut lines for the singles formats, with no live update; tournament artifacts; finalists and matches from the management software; fines; the reports that replace the Tournament Director's workbook (D-59). If some of them do not fit, they move to a later release then.

**Not included:** checking bowlers in, assigning lanes or entering scores on the website; the prize fund; offline use; teams; Baker scores; working out cuts other than the squad cut, or running finals and match play, on the website; the lane pattern library's own page.

## Later order of work

Proposed. Steps 1 to 6 are useful by themselves. Steps 7 to 9 move together, unless changes made on the website are also written back to the management software (Q-18). They can still be built behind flags over several releases.

| Step | Contents |
| --- | --- |
| 1 | Lane pattern library in the Management Portal. Any time after #293 |
| 2 | v1.6.0 |
| 3 | Portal setup, prize fund. A setting the management software still edits shows read only |
| 4 | Standings, and live updates for squad scores |
| 5 | Cuts and seeding worked out beside the management software, with differences reported to staff |
| 6 | Bowlers, memberships and credits in the Management Portal |
| 7 | Check-in, lanes, teams and recap sheets |
| 8 | Score entry, with the four parts listed under Offline. Offline follows as its own feature |
| 9 | Finals, points, closing out and season stats. Match play and results when ready (D-23) |
| 10 | Shut down the management software and remove what connects it to the website |

Open issues that touch this work: #81 (reverse a team forfeit), #123 (tournament links, such as a live stream), #131 (merge bowlers) and #300 (block registration until an SSN is on file).

### Reports

The Tournament Director's workbook was reviewed on 2026-12-02 (D-59). The reports are built around what each recipient gets, not the workbook's tabs:

| Recipient | Gets | Ticket |
| --- | --- | --- |
| Bowling center | Lineage statement, with its payment | #316 |
| Bowlers | Prize and award list, tournament financial report, cut sheet and bracket | #317, #318, #320 |
| USBC, within 30 days | Financial report figures, prize list, participation report, SMART list | #319 |

- **Lineage** is what NEBA pays the center for games bowled: both the rate for one bowler's game and the total owed (D-60).
- Reports are saved as tournament artifacts (D-62) and printed as PDFs made with QuestPDF (D-63, [ADR-0012](../../adr/0012-questpdf-for-printed-reports.md)).
- Fines (#321) come before the financial report (#318).

## Open questions

### For v1.6.0

Each is an unchecked box in its ticket.

| # | Question | Ticket |
| --- | --- | --- |
| Q-7 | Who sees reservations? A list before the tournament may have value. That they come to the website is settled (D-90) | #310's Q2 |
| Q-38 | Confirm the target: 10 seconds or less from saving in the management software to showing on the page | #310's Q1 |
| Q-48 | Pattern: one or several, changes after the reveal, Mark Truncated | #307's Q1, Q2 and Q4 |
| Q-51 | Recording "did not finish" on a registration when scores come over | #309's Q5 |
| Q-56 | What do the create and edit pages offer while the portal's feature flag is off? | #307's Q5 |
| Q-57 | Walk through USBC's portal: what it shows and asks for, and what changes so the website's figures agree (including the $67.65 prize fee per entry) | #319's Q1 |

One more is only in its ticket: the names of the areas and permissions and who holds them (#306's Q1).

### Not blocking

| # | Question |
| --- | --- |
| Q-8 | A way to opt out of showing a name, and whether youth names should show (D-25) |
| Q-42 | The points pattern, written down |
| Q-45 | Teams come over after v1.6.0 (D-43). When, and how does that fit the new team check-in? |
| Q-50 | How to store Baker scores, for Baker qualifying and for Baker finals in team events |

### Before check-in and lanes

| # | Question |
| --- | --- |
| Q-11 | One page or two, from mockups of both |
| Q-12 | What the check-in window does, step by step |
| Q-13 | How reservations work, and whether a third-party feed is real and near. Pinwheel already takes pre-paid entries (D-69) |
| Q-14 | How does a team check in? Who may break or change a team? |
| Q-15 | How is payment taken, and are the amount and method recorded? What are the refund rules? Registrations already record pre-paid and NEBA-paid entries (D-69) |
| Q-16 | May Invitational bowlers with fewer than three results be checked in? |
| Q-18 | Write changes back to the management software, or move check-in through completion together? |
| Q-49 | Letters for six to a pair. Not needed while the management software assigns letters |

### Before score entry and offline

| # | Question |
| --- | --- |
| Q-19 | What marks a game's or squad's scores as verified and closed? |
| Q-20 | Who may settle a conflict, and who may change a score after the squad closes? |
| Q-21 | May a score be entered for a bowler with no lane, or one moved after a breakdown? |
| Q-22 | How long may a device stay offline and signed in? Shared or personal devices? |
| Q-23 | Does the Google Sheet stay as a fallback, and which copy is right if both are used? |

### Before finals, closing out and reports

| # | Question |
| --- | --- |
| Q-24 | Are entry points set per tournament, or fixed by type and season? Finals tiers and side cut ratios are settled (D-83) |
| Q-25 | Prize fund: by place, side cut, or both? Who sets it, and when? How do ties and added money work? |
| Q-27 | Is the projected cut public? |
| Q-28 | Later (D-23): how are match play, double elimination (Masters), round robin (Invitational), Baker and step ladder modeled? |
| Q-29 | What may be corrected after completion, by whom, and do results, stats, Series and 1099 totals follow? |
| Q-52 | Guaranteed finals spots: where to store them. Masters always has 16. The Tournament of Champions has at least 16 finalists (D-57, D-65), with the normal squad cut. The Invitational guarantees the top bowlers in points at the time, and how many needs confirming |

### Any time

| # | Question |
| --- | --- |
| Q-34 | How long are check-ins, payments and lane assignments kept? |
| Q-35 | Is a training or demo tournament needed so helpers can practice? |

## Decision log

PO = product owner. *Proposed* decisions are recommendations nobody has confirmed.

| # | Date | Decision | Status |
| --- | --- | --- | --- |
| D-1 | 2026-12-01 | Run tournaments from one module in the Management Portal | Superseded by D-2 |
| D-2 | 2026-12-01 | A separate Tournament Portal, in the same website, on the Management Portal's frame. #293 does not change | Accepted direction |
| D-3 | 2026-12-01 | Announcing is the public site, running one tournament is the Tournament Portal, across tournaments or people is the Management Portal | Accepted with D-2 |
| D-4 | 2026-12-01 | Entry is a link on the public tournament page, "Open in Tournament Portal", shown by permission | PO |
| D-5 | 2026-12-01 | Creating a tournament stays on the public site with today's fields. The other settings the management software asks for are set later in the portal | PO idea, agreed |
| D-6 | 2026-12-01 | Lane pattern library is a Management Portal module. Assigning the pattern and reveal time moves to the portal | PO idea, agreed |
| D-7 | 2026-12-01 | Bowlers see lane assignments live. First mirrored from the management software, later from the portal | PO |
| D-8 | 2026-12-01 | Lane assignments stop showing when a tournament is Completed, Truncated or Cancelled | PO |
| D-9 | 2026-12-01 | Scores are loaded in batch from the Google Sheet until entry is on the website. Then the public sees them live | PO |
| D-10 | 2026-12-01 | Score entry was first proposed on the public scores page | Superseded by D-11 |
| D-11 | 2026-12-01 | Score entry is in the portal; public scores are read only | PO |
| D-12 | 2026-12-01 | Once the website can edit something, the management software cannot. Its page for it is removed; its records may be updated from the website. No per-tournament marker of which system owns it | PO. Replaces a proposed marker, which would have blocked website edits while the management software runs |
| D-13 | 2026-12-01 | Check-in and lanes as two screens | Superseded by D-14 |
| D-14 | 2026-12-01 | Check-in and lanes on one page: drag and drop, an unassigned list, and a window to create a check-in with an optional lane. Mock up both ways before building | PO, subject to design (Q-11) |
| D-15 | 2026-12-01 | Offline is its own feature. Score entry needs it most; check-in is at the desk | PO |
| D-16 | 2026-12-01 | Score entry starts with the four parts listed under Offline so offline can be added later | Proposed |
| D-17 | 2026-12-01 | One SSE stream per squad from the API; saves over HTTP; no custom WebSocket; WebAssembly only for score entry | Superseded by D-30 |
| D-18 | 2026-12-01 | Build on the website behind feature flags while the management software feeds it, then switch | PO |
| D-19 | 2026-12-01 | Permissions become fine-grained as work moves to the website | PO. The list under Permissions is proposed |
| D-20 | 2026-12-01 | Website routes: `/tournaments/{id}/portal`. Replaces the proposed `/tournament-portal` | PO |
| D-21 | 2026-12-01 | API routes follow REST practice and do not mention the portal | PO |
| D-22 | 2026-12-01 | Release 1 is lane assignments mirrored from the management software into the website's own tables, with SSE to the tournament page | PO |
| D-23 | 2026-12-01 | Match play is not needed now. Results keep coming from the management software until match play and its records move | PO |
| D-24 | 2026-12-01 | Points and prize fund can be portal features. Prize fund 1.0 only sets amounts | PO. How the amounts are compared with those recorded in the management software is proposed |
| D-25 | 2026-12-01 | Youth names show, as today. No opt-out exists; a follow-up may add one | PO (current behavior, not an endorsement) |
| D-26 | 2026-12-01 | Deploy on a tournament day only for an emergency hotfix | PO |
| D-27 | 2026-12-01 | An outage plan is a general question for the whole system, outside the portal | PO |
| D-28 | 2026-12-01 | The Management Portal rule is reworded to match "What belongs where" | PO |
| D-29 | 2026-12-01 | The Tournament Director's Excel reports are incorporated when the portal tickets are written | PO |
| D-30 | 2026-12-01 | SSE for the public. WebSocket (SignalR) for people entering scores, for notices and presence; saves over HTTP. WebAssembly only for score entry | SSE: PO. WebSocket: PO's preference, adopted. HTTP saves and WebAssembly: proposed. The browser reading the stream is superseded (#310, ADR-0013) |
| D-31 | 2026-12-01 | The portal starts in v1.6.0: a parent ticket with sub-issues, as v1.5.0 did for Management. It includes bringing over registrations with lane assignments, and displaying squad scores with no SSE | PO. Extends D-22 |
| D-32 | 2026-12-01 | Earlier squads' lanes stay until the tournament ends. Name and lane only for now; side cut marks come when the website does advancement | PO |
| D-33 | 2026-12-01 | A lane shows publicly as soon as it is assigned. In the portal, dropping on a pair picks the letter from the max per pair | PO |
| D-34 | 2026-12-01 | The real Registration model is built, not a temporary table. "Check-in" may be renamed Registration | PO |
| D-35 | 2026-12-01 | The problem with evening squads on a tournament's last day (#308) is fixed in v1.6.0. The feature flag can hide lanes mid-event, enforced in the API | PO. The flag's part is superseded (#310) |
| D-36 | 2026-12-01 | After an update from the management software is saved, the event is pushed so connected pages update at once | PO. How to shorten the wait before the work starts is proposed |
| D-37 | 2026-12-01 | The portal ships in v1.6.0 with the functions that belong in it as if it had always existed. First: the actual lane pattern and its reveal time. Pattern categories stay on create and edit. Prize fund is in the portal, but later than v1.6.0 | PO. Settles Q-43, refines D-6 and D-24 |
| D-38 | 2026-12-01 | Spot letters by max per pair: 2 is A-B; 3 to 5 fill A-C-B-D-E with E on the right lane; 6 adds F, with E on the left and F on the right. Baker is A to E and AA to EE. For lanes assigned on the website | PO. Refines D-33. **The six case is superseded by D-40** |
| D-39 | 2026-12-01 | Team check-in should change from working teams out from lane order | PO. How is open (Q-14) |
| D-40 | 2026-12-01 | Letters for six to a pair are a follow-up for when the website assigns letters (Q-49). Max 2 is one bowler on each lane | PO |
| D-41 | 2026-12-01 | Pattern and saved categories may disagree. Where a viewer may see the pattern, the display is built from the pattern, whatever categories were saved. Otherwise the saved categories show | Superseded by D-55 |
| D-42 | 2026-12-01 | Only people permitted to set the pattern see it before the reveal, and they see it on the public page as today | PO |
| D-43 | 2026-12-01 | Team events show lane assignments like singles in v1.6.0. No teams come over | PO |
| D-44 | 2026-12-01 | Squad scores show for Singles, Non-Champions, Tournament of Champions and Senior / Women, for every tournament that has them. Doubles and trios wait for teams | PO. *Superseded in part by D-102* |
| D-45 | 2026-12-01 | Squad score order: total, then high game, then next high game, and so on | PO |
| D-46 | 2026-12-01 | The management software's squad cut ratio comes over in v1.6.0 and squad cut lines show | PO |
| D-47 | 2026-12-01 | Baker scores need their own storage, shared by Baker finals, for 2026 forward. 2019 to 2025 have only win or loss | PO. Design open (Q-50) |
| D-48 | 2026-12-01 | Squad scores show for Senior, Women and Senior / Women, though only the combined type is run today. Cancelled tournaments hide squad scores; Truncated show them. Youth has no scores. Masters and Invitational wait. Tournament of Champions shows scores and the normal squad cut line | PO. Refines D-44. *Superseded in part by D-102* |
| D-49 | 2026-12-01 | A bowler without every game did not finish and cannot advance. Until a registration records it, the API returns them as a separate group | PO. Recording it is open (Q-51) |
| D-50 | 2026-12-01 | While a tournament is still to finish, the page says at large and side cuts are not shown yet. Past tournaments do not. A tab for them is the likely later design | PO |
| D-51 | 2026-12-01 | The PO brings in the Baker scores that already exist, once there is somewhere to store them | PO. Refines D-47 |
| D-52 | 2026-12-01 | Setting a tournament's lane pattern has its own permission. Tournament Directors and Webmasters hold it | PO. Settles Q-32 |
| D-53 | 2026-12-01 | Each feature's ticket settles whether it needs a new permission or can use an existing one. A new one is the default | PO. Refines D-19 |
| D-54 | 2026-12-01 | The management software's pattern screen no longer matters, since the website manages lane patterns | PO. Settles part of Q-48 |
| D-55 | 2026-12-01 | The length and ratio categories always show, before and after the reveal, as today. With no pattern set they are the saved ones; with one set they come from the pattern. Only the pattern's details, such as its name or Kegel link, wait for the reveal | PO. Replaces D-41 |
| D-56 | 2026-12-01 | A paid entry counts toward the cut, even one who did not finish or has no scores. A refunded entry does not | PO. Settles part of Q-47 |
| D-57 | 2026-12-01 | The Tournament of Champions has at least 16 finalists. More entries move it to a higher tier: 81 entries would make 24 finalists | PO. Refines D-48. *Superseded in part by D-102* |
| D-58 | 2026-12-01 | Editing Hall of Fame photos stays where it is. Editing a Series may move to the Management Portal | PO. Refines D-28. The Series move is not planned |
| D-59 | 2026-12-02 | The Tournament Director's workbook is replaced by reports built around what the center, bowlers and USBC each get: #313 and #315 to #320, all in v1.6.0 for now. Data the website holds or can work out is never typed again | PO. Settles Q-6, fulfils D-29 and #305's Q1 |
| D-60 | 2026-12-02 | Lineage is what NEBA pays the center for games bowled: the rate for one bowler's game, and the total. Games bowled = qualifying games bowled + finals games bowled; games not finished, roll-offs and forfeits are not billed. The rate and the trophy donation (default $50) are set for each tournament in the portal | PO. Settles Q-30. The glossary's earlier use of Lineage for the chain of editions became Previous Tournament |
| D-61 | 2026-12-02 | If something can be done without a tournament ID, it does not belong in the Tournament Portal. 1099s and adding bowlers are Management Portal work | PO. Refines D-3 |
| D-62 | 2026-12-02 | Tournament artifacts: files kept for one tournament, made by the portal or uploaded (PDF, Word, Excel, images). Each has a display name and is public or staff only, file by file. Making a report again replaces it, with no history. The workbook printouts already made are uploaded for past tournaments | PO |
| D-63 | 2026-12-02 | Printed reports are PDFs made with QuestPDF (ADR-0012) | PO |
| D-64 | 2026-12-02 | Finalists are set by entries so that at worst 1 in 5 advance (80 entries take 16, 81 take 24). Each tournament side cut stores its own ratio, 1 in 7 today. A side-cut bowler who advances another way still takes a side cut spot | Superseded by D-83 |
| D-65 | 2026-12-02 | Senior / Women finals work as singles. Tournament of Champions matches are two games, single elimination, on total | PO. Refines D-57 |
| D-66 | 2026-12-02 | Finalists and matches come over read only from the management software in v1.6.0 (#315), for tournaments bowled after release. Past finals come later with a port plan, and until then the uploaded printouts are the record. Team brackets wait for teams; team results show partners by shared place | PO. Refines D-23 and D-31 |
| D-67 | 2026-12-02 | NEBA no longer gives credits, including high game out of the money credits | PO |
| D-68 | 2026-12-02 | Side prizes: high qualifier ($75, and 5 points already counted in the result's points), high side-cut score out of the money, balls by score and by raffle, and a ball to the first bowler out of the money. Amounts are set for each tournament in the portal. A youth bowler's prize goes to SMART unless staff mark that they have gone adult | PO. Settles Q-26 |
| D-69 | 2026-12-02 | Registrations record an entry NEBA pays for (counted at the entry fee), an entry pre-paid through Pinwheel, the membership bought at check-in, and USBC's participation fee for a non-member (#309) | PO. Informs Q-13, Q-15 and Q-44 |
| D-70 | 2026-12-02 | Expenses per entry (Invitational prize fund, salaries for the Tournament Director and manager, technology, general fund) are set for the season in the Management Portal and can change for one tournament. Added money received starts from the tournament page and can be overridden. A tournament's income and expenses are public | PO |
| D-71 | 2026-12-02 | The money and report permissions are held by Tournament Directors, Managers, Admins and Webmasters | PO |
| D-72 | 2026-12-02 | "Bracket and side cut management" meant the Senior / Super Senior / Women side cuts and the finals bracket (#315) | PO. Settles Q-31 |
| D-73 | 2026-12-02 | The website is where staff fill in USBC's portal from. Submitting the USBC report on the website saves the files sent to USBC as tournament artifacts. Checking prize lists against USBC Rule 308 is a possible backlog item | PO |
| D-74 | 2026-12-02 | The financial report's other income line covers fines only (#321). Name tags, shirts and other income are left out, and the ambassador program has ended. Replaces the planned fines and other income module | PO |
| D-75 | 2026-12-02 | Fines are a list kept in the Management Portal, each with a name and default amount, starting with Incomplete scoresheet $10, Improper shirt $10 and Conduct $25. The Tournament Director decides the amount of each bowler fine. No change of price for one tournament | PO. **The starting fines are superseded by D-94** |
| D-76 | 2026-12-02 | A bowler fine records the bowler, fine, amount, optional note, the tournament where given (required) and optionally the squad. Payment is in full, in cash, with a date and the tournament and squad where paid; it may differ from where given, or be between tournaments. Fines outside a tournament wait for a real case | PO |
| D-77 | 2026-12-02 | A bowler fine entered by mistake is deleted; one the bowler is let off is waived with a reason. Both apply only to unpaid fines, even after completion. A complete tournament takes no new fines or payments; an older debt that turns up is added by script | PO. **Superseded by D-95** |
| D-78 | 2026-12-02 | Only paid fines are income, at the tournament and squad where paid, with a Finals line in the cash check. They go to the general fund. The public report shows one Fines total with no names | PO |
| D-79 | 2026-12-02 | A bowler with an unpaid fine cannot enter a tournament. Enforced when check-in moves to the website; until then the portal lists unpaid fines of bowlers registered | PO |
| D-80 | 2026-12-02 | Each fine action has its own permission, held by Tournament Directors, Managers, Admins and Webmasters | PO. Refines D-53 and D-71 |
| D-81 | 2026-12-02 | Bowler fines are changed, deleted and waived in the Tournament Portal, also after the tournament is complete, since they relate to tournaments. Fines outside a tournament are discussed if ever allowed | PO. Settles Q-58 |
| D-82 | 2026-12-02 | A fine can be paid at a Truncated tournament. A Cancelled tournament takes no fines or payments, since no one is there | PO. Settles Q-59 |
| D-83 | 2026-12-18 | From the first tournament of 2027, finalists are entries ÷ 5, rounded down. Squad cuts take 1 in 6 of each squad and at large fills the rest. Each tournament side cut stores its own ratio, 1 in 7 today, with spots rounded down. A side-cut bowler who advances another way still takes a side cut spot; one who did not otherwise qualify is added on top. At most 64 make the bracket, and seeds 65 and lower are paid a cash spot, however they qualified. The bracket is the largest power of two that fits: the lowest seeds bowl a play-in, the first round, and the top seeds get byes. The Tournament of Champions keeps at least 16 finalists | PO, 2026 Annual Meeting (#358). Replaces D-64 and the tier example in D-57. Settles part of Q-24. *Superseded in part by D-112* |
| D-84 | 2026-12-20 | A permission covers every tournament. Giving a helper one tournament can be looked at again when the desk or score helper role arrives | PO. Settles Q-17 and #306's Q2 |
| D-85 | 2026-12-21 | Cancelling, truncating and deleting a tournament are admin tasks, so they live in the Tournament Portal, in a danger zone on its overview, and no longer on the public page. The permission to truncate and cancel, or to delete, opens the overview by itself. Creating and editing stay on the public site, where the button reads "Edit details" | PO |
| D-86 | 2026-12-22 | A tournament has one lane pattern. Only the Masters has had two. The database still records rounds, so a later ticket can add a second | PO (#307) |
| D-87 | 2026-12-22 | The lane pattern and its reveal time can change at any time, also after the reveal and after the tournament starts. The Discord announcement is posted once only. No feature flag | PO (#307) |
| D-88 | 2026-12-22 | The portal's other sample areas stay until their tickets build them, marked with an asterisk in the sidebar. None reaches production | PO (#307) |
| D-89 | 2026-12-23 | The record is a Registration and an unpaid one is a Reservation. "Check in" stays the name of the action at the desk | PO (#309). Settles Q-46 |
| D-90 | 2026-12-23 | Reservations come over as well as paid check-ins, and every past check-in in the management software is loaded | PO (#309). Settles part of Q-7 |
| D-91 | 2026-12-23 | A registration records Reserved or Paid and the membership bought with it. An entry NEBA pays for, a pre-paid entry and USBC's participation fee come with the tickets that let staff set them (#318, #319) | PO (#309). Settles Q-44 |
| D-92 | 2026-12-23 | A reservation still unpaid when the tournament completes is kept. Nothing marks a no-show until the Complete Tournament page (#374). Staff leave a no-show's reservation in the management software and delete one only when the bowler cancels | PO (#309) |
| D-93 | 2026-12-23 | The 1099-NEC entry count is the number of paid registrations, for every format, never divided by team size | PO (#309) |
| D-94 | 2026-12-24 | The staff list of a squad's lanes shows one box for each pair, with how full it is, such as "3 of 5". Empty lettered spots are not drawn. The most per pair copies the management software's rule until each squad stores its own | PO (#367) |
| D-95 | 2026-12-24 | In a pair's box a bowler shows with the letter only, such as "C". A Hall of Famer has the Hall of Fame logo beside the name. Counts above the boxes give paid, reserved, re-entries, memberships, pairs in use and paid Hall of Famers | PO (#367) |
| D-96 | 2026-12-24 | The page is called Lane Assignments. It replaces the sample area of that name and keeps its address | PO (#367) |
| D-97 | 2026-12-24 | The list of fines starts with four: Incomplete scoresheet $10, Improper shirt $10, No-call no-show $10 and Conduct $25 | PO (#321). Refines D-75 |
| D-98 | 2026-12-24 | No fines are given or paid before a tournament's start date. A Truncated tournament takes new fines. A complete tournament takes new fines but no new payments, and none of its payments are undone. A fine entered by mistake is deleted and one the bowler is let off is waived with a reason; both apply only to unpaid fines, whatever the tournament's status | PO (#321, #374). Replaces D-77. Refines D-82 |
| D-99 | 2026-12-24 | The bowler picker on a tournament's fines page offers bowlers registered there, reserved or paid, with a search of all bowlers for anyone else | PO (#321) |
| D-100 | 2026-12-24 | The fine permissions are `FineTemplates.Create`, `Edit` and `Delete`, and `Fines.View`, `Give`, `Edit`, `Delete`, `Waive` and `RecordPayment` | PO (#321). Refines D-80 |
| D-101 | 2026-12-25 | A tournament's side cuts are set on a Side Cuts page under Setup, with its own permission, `Tournaments.SetSideCuts`. Each has a priority and a ratio, and the same priority number combines side cuts. A bowler is in one side cut, the lowest number they fit on the day their squad bowls. Lane Assignments shows the counts and colors. Changes do not reach the management software. Who advances or cashes is not worked out | PO (#377) |
| D-102 | 2026-12-27 | The Tournament of Champions does not show squad scores. Singles, Non-Champions, Senior, Women and Senior / Women do | PO (#311). Replaces that point of D-44, D-48 and D-57 |
| D-103 | 2026-12-27 | Squad scores show squad cuts only. At large and side cuts are a later ticket | PO (#311). Settles Q-47 |
| D-104 | 2026-12-27 | A tournament with no number of games per squad uses the most games any bowler in the squad has | PO (#311). Settles Q-53 |
| D-105 | 2026-12-27 | While a squad is only partly imported, a bowler without every game shows as did not finish until the next import | PO (#311). Settles Q-54 |
| D-106 | 2026-12-27 | Tournaments of a type no longer offered show no squad scores | PO (#311). Settles Q-55 |
| D-107 | 2026-12-27 | `Scores.View` opens a Scores page under Competition, for Admin, Webmaster, Tournament Director and Manager | PO (#368) |
| D-108 | 2026-12-27 | The staff Scores page shows the public page's marks and cut, adds the position, and prints a score sheet | PO (#368) |
| D-109 | 2026-12-27 | Score entry is its own screen, by lane pair, reached from the Scores page. That page is then the standings and may be renamed | PO (#368) |
| D-110 | 2026-12-27 | Once score entry brings squad completion, the printed score sheet says "Unofficial" until the squad is complete | PO (#368) |
| D-111 | 2026-12-29 | Tournament artifacts ship first as a file store: a name, a category, public or staff only, and an optional squad. What kind of report a file is, and replacing it when the report is made again, come with the report tickets. No feature flag | PO (#313). Refines D-62 |
| D-112 | 2026-12-29 | From 2027, D-83 does not hold for the Tournament of Champions. Its rule is not set, so the website refuses its cut until it is | PO (#320) |
| D-113 | 2026-12-29 | The website draws the bracket, on one landscape page for any field from 2 to 64. Challonge is not used | PO (#320, #386) |
| D-114 | 2026-12-29 | The finals reports are the cut sheet, the match play bracket and the finals recap sheets. Completing a tournament saves the cut sheet and bracket as public files, and later changes to scores or match play remake them | PO (#320) |
| D-115 | 2026-12-29 | A finalist who qualifies and does not bowl stays in their list, marked "Did not bowl finals". Whoever took the spot shows under At Large, marked "Replacement" | PO (#320). #399 can change it |
| D-116 | 2026-12-29 | From 2027, a bowler tied for the last at large spot who would also get in through a side cut does not roll off. Open side cut spots are used first, then at large | PO (#320) |
| D-117 | 2026-12-29 | A tie prints as score, dash, roll-off, such as 235-40. A tied match with no roll-off entered says "Roll-off not entered" | PO (#320) |
| D-118 | 2026-12-30 | A tournament with no finals ratio has no at-large cut. That is not the normal setup, so the Portal Overview warns about it. The squad cut ratio stays required | PO (#320) |
| D-119 | 2026-12-31 | The lineage statement may include projected games: a squad not yet bowled counts its entries, and undecided finals come from the number of finalists. Finals games are typed only where the website cannot work them out. A Baker game is one team on one lane. A cut-short event bills the games scored, a squad stopped partway included; Baker has no scores, so it bills every squad. Staff make a statement official, which keeps its figures and a staff-only PDF, after a warning when games are projected. The permission is `Tournaments.ManageLineage`, for Admin, Webmaster, Tournament Director and Manager | PO (#316). Replaces the "games bowled" rule of D-60 for estimates |
