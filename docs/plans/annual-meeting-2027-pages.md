# 2027 static page updates (#358)

Scope: static page copy only. Portal issues (#315, #320, #308), data (board list, 2027 schedule) and Google Docs edits are not in this plan.

Source for the finals rules: the "NEBA Tournament Rules (Codified)" Google Doc, Rules 500–503.

## Finals wording (used on About, Things to Know and FAQ)

- **1 in 5** entries make the finals, rounded down (49 entries → 9).
- **1 in 6** of each squad is guaranteed a spot. The next best scores fill the rest.
- **Seniors (50+), Super Seniors (60+) and women:** 1 in 7 of each are guaranteed. Anyone who did not already qualify is **added on top** of the 1 in 5.
- **Bracket:** single-game elimination. If the number of finalists is not 4, 8, 16, 32 or 64, the lowest seeds bowl a **play-in** game and the top seeds get byes.
- **64 maximum.** When more than 64 qualify, anyone seeded 65th or lower is paid a cash spot instead, however they qualified (squad cut, at-large or side cut). This can happen below 325 entries: 300 entries give 60 finalists, and 5 side cut additions make 65, so the 65th seed cashes.

The ticket says side cuts are "absorbed". The rules doc adds them on top, so this plan follows the doc and the ticket line should be fixed.

## About (`About/About.razor`)

### Tournament Format panel

The five-step graphic stays. The paragraph under it becomes:

> 1 in 5 entries qualify for match play, with 1 in 6 from each squad guaranteed. 1 in 7 Seniors (50+), Super Seniors (60+) and women are also guaranteed, in addition to the 1 in 5, based on at least 7 entries.

Squad badge: `Saturday @ 4:30 PM` (was 6:00 PM).

### "Qualifying Structure" table → "How the Finals Work"

The 11-row entries/qualifiers/byes table goes away.

```
How the Finals Work

  1 in 5            +  Side cuts              →  Bracket
  of all entries       1 in 7 Seniors,            Single-game elimination,
  make match play      Super Seniors, women       64 bowlers at most

• 1 in 6 of each squad is guaranteed. The next best scores fill the field.
• When the field is not 4, 8, 16, 32 or 64, the lowest seeds bowl a play-in
  game. The top seeds get byes.
• Example: 35 finalists. Seeds 1–29 get a bye, seeds 30–35 bowl a play-in,
  and the 3 winners complete a bracket of 32.
• 64 bowlers at most. If more qualify, seeds 65 and lower
  are paid a cash spot.
```

### Bowler of the Year Points

| Line | Now | Proposed |
|---|---|---|
| 10 points | Cash but do not qualify for match play (294 entries+) | Cash but do not make the match play bracket |
| 60 points | …champion if fewer than 40 finalists | …champion if 32 or fewer finalists |
| 72 points | Match play champion (40 or more finalists) | Match play champion (more than 32 finalists) |

A play-in counts as the first round. With 33 finalists, seeds 32 and 33 play in: the loser gets 15 points, and the winner meets seed 1 in the round of 32, which is round 2 (22 points). The 15 and 22 lines do not change.

The 10-point line drops the entry count, because a bowler can now cash as the 65th seed below 325 entries.

### Board of Directors panel

No change. It links to the bylaws and names nobody.

## Things to Know (`About/ThingsToKnow.razor`)

| Section | Proposed |
|---|---|
| 35-Mile Rule | "Saturday (4:30 PM)" replaces "Saturday night (6 PM)" |
| Lane Courtesy | "**One-lane courtesy** for the whole tournament. A first problem gets a verbal warning, then fines, then suspension for repeat offenses." |
| Qualifying | "Squads: **Saturday 4:30 PM, Sunday 9 AM, Sunday 12:30 PM.**" |

The cut list becomes:

| Label | Text |
|---|---|
| Finalists | 1 in 5 entries make match play, rounded down (e.g., 124 entries → 24). |
| Squad Cut | 1 in 6 of each squad is guaranteed (e.g., 48 bowlers → top 8). Each squad leader is guaranteed a top-3 seed. |
| At-Large Cut | The next best scores fill the remaining spots. |
| Seniors / Women / Super Seniors | 1 in 7 of each are guaranteed. Those who did not already qualify are added on top of the 1 in 5. |
| Match Play | Lanes are re-oiled before match play (except in single-squad tournaments). Roll call at about **3:30 PM Sunday**. Single-game elimination, 64 bowlers at most. If the field does not fill a bracket evenly, the lowest seeds bowl a play-in game and top seeds get byes. Bowlers may change ball surface before each round. |

## FAQ (`About/Faq.razor`)

| Question | Proposed |
|---|---|
| Typical format | "…five-game qualifying squad followed by single-game elimination finals. 1 in 5 entries make the finals, plus guaranteed Senior, Super Senior and women's spots. There are typically three squads: Saturday at 4:30 PM…" |
| I have an idea… | Add: "2027 board meetings: March 10, June 9, September 29 and December 18 (annual meeting)." |

Four meetings is still "quarterly", so the frequency wording stays.

## Privacy (`Pages/Privacy.razor`)

New paragraph under **Sharing**:

> Tournament scores and results that are public on this site may also be made available to partners NEBA has approved.

"Last updated" becomes the ship date.

## Suggested Tournament Rules wording (for the board's doc)

Rule 500a, item 4:

> No more than sixty-four (64) qualifiers advance to the bracket. When more than sixty-four (64) bowlers qualify, those seeded sixty-fifth (65th) or lower, however they qualified, are paid a cash spot and do not advance to the bracket.

Rule 106a ties cash-only spots to 325 entries, so it needs the same change.

## Not included

- The Masters stays on the pages. It is only off the 2027 schedule, which is data.
- Practice time changes (flat 10 minutes, scoring starts at the listed time): still to be voted by email.
- Existing mismatches, not from the meeting: About and Things to Know disagree on name letter height and headbands, and the rules doc announces oil patterns "the Sunday before" while the site says "at least 7 days".
