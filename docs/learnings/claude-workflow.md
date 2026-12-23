# Claude workflow

Why `CLAUDE.md` has a Working Style section, what ships with it, and what it is expected to save. Source: the "Getting the most out of Opus 5.6" guide, applied to Dave's sessions.

## What shipped

| Piece | Where |
|---|---|
| Testing budget, scope, plan/progress, independent thinking, fresh-eyes rule | `CLAUDE.md` Working Style |
| Fresh-context critic (read-only) | `.claude/agents/fresh-critic.md`, run via `/critique` |
| Specific second review round | `/second-pass` |
| Idea or attachment to GitHub issue, ticket only | `/issue` |
| Pasted-output debugging without probe-per-turn | `/debug-paste` |
| Full-problem prompt templates | `.claude/prompts/README.md` |

Everything is additive and reversible: delete the section and files to undo.

## Ranking (hours per week are guesses, not measurements)

Evidence comes from 11 Claude Code sessions in 90 days (excerpts only). It is strong for issue-creation loops and scope surprises, thin for "make it better" follow-ups, and thin for describing images instead of attaching them (he mostly attaches).

| # | Improvement | Est. h/week | Evidence |
|---|---|---|---|
| 1 | Testing budget plus "run once" rule (long sessions rebuilt and re-ran the whole suite; 4,629 website tests) | 1.5-3 | Medium |
| 2 | `/issue`: labels, milestone, duplicates and questions in one pass | 1-2 | Strong (#347, #348, #349) |
| 3 | Scope rule: a ticket request stays a ticket | 0.5-1.5 | Strong (#347 branch surprise) |
| 4 | `fresh-critic` and `/critique` on mockups and issue text | 0.5-1.5 | Medium |
| 5 | `/debug-paste` and get-it-yourself rule (curl and console loops, #325) | 0.5-1 | Medium |
| 6 | Full-problem prompt templates and `/second-pass` | 0.5-1 | Weak for vague follow-ups, medium for multi-turn requirements |

## Not adopted

- "Sacrifice grammar" style rules: none found in this repo.
- API settings (`max_tokens`, compaction): this repo uses Claude Code, not the API directly.
- Time-target rule ("aim for 60 minutes"): useful for unattended runs; add it per prompt.
- A `permissions.allow` list for read-only git, gh, build and test commands: auto mode blocked the edit to `.claude/settings.json`, so it is left for Dave to decide.

## Review after two weeks

If a rule never changed behavior, delete it. Keep `CLAUDE.md` near 200 lines.
