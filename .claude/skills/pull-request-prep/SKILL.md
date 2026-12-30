---
name: pull-request-prep
description: Review pending changes against main (or a specified branch), flag issues, and generate a copy-paste PR description. Not for opening the PR (create-pull-request), a hotfix branch (hotfix) or a correctness-only review (code-review). Usage: /pull-request-prep [base-branch]
---

Prepare a pull request by reviewing all changes, flagging issues against project standards, and producing a markdown PR description ready to paste into GitHub.

## Arguments

- **base-branch** (optional) — the branch this PR will merge into. Defaults to `main`.

## Steps

### 1. Establish the diff

```
git diff <base-branch>...HEAD
git log <base-branch>...HEAD --oneline
git diff <base-branch>...HEAD --name-only
```

If the diff is very large, group the review by slice (Features/{Feature} → Contracts → Blazor/Website → Tests).

### 1b. Refresh the dotnet skills

Update the dotnet/skills marketplace and its installed plugins so the later review steps use current guidance:

```
claude plugin marketplace update dotnet-agent-skills
claude plugin update dotnet-upgrade@dotnet-agent-skills
claude plugin update dotnet11@dotnet-agent-skills
claude plugin update dotnet-blazor@dotnet-agent-skills
claude plugin update dotnet-data@dotnet-agent-skills
claude plugin update dotnet-aspnetcore@dotnet-agent-skills
claude plugin update dotnet-test@dotnet-agent-skills
```

If a command fails (offline, plugin not installed), note it under **💡 Suggestions** and continue. A plugin update takes effect after a Claude Code restart, so say so in the review when any plugin changed version.

### 2. Run npm audit

Run `npm audit` at the repo root. This check always runs, regardless of whether `package.json`/`package-lock.json` changed on this branch — a failing JS test can be caused by an advisory that landed upstream since the lockfile was last touched, not just by a diff on this branch.

- If `npm audit` reports no vulnerabilities, note that in the **✅ Looks Good** section (step 6) and move on.
- If it reports vulnerabilities, record each one (package, severity, advisory) for the **🚫 Blockers** or **⚠️ Should Fix** section (step 6) — severity `high`/`critical` is a 🚫 Blocker, `moderate`/`low` is ⚠️ Should Fix. State whether `npm audit fix` resolves it without a breaking major-version bump; if it does, apply the fix and note that it was applied. If a fix requires `--force` (a breaking upgrade), do not apply it — flag it instead and let the user decide, Lockfile changes must be regenerated on Linux, so run any `npm install` or `npm audit fix` in a `node:24-slim` container, not directly on macOS.

### 3. Check for plans/mockups (main only)

Only when **base-branch is `main`** (or was left as the default): check `docs/plans/` and `docs/plans/mockups/` for anything new or changed on this branch —

```
git diff <base-branch>...HEAD --name-status -- docs/plans/
git status --porcelain -- docs/plans/
```

These are working documents for the feature, not project history — by default they should be deleted before the PR merges to main, so they don't carry forward once the feature ships. For each file or mockup folder found:

- Delete it, **unless** there's a concrete reason to keep it (e.g. the plan doubles as ongoing design reference for a phased/multi-PR feature, or the mockups are linked from a doc that stays). If so, keep it and call out the reason explicitly in the Pre-PR Review output (a new **📐 Plans & Mockups** section — see step 6) rather than deleting silently.
- If deleted, note it in that same section so the user can see what was removed and why.

A plan that spans several PRs (such as `docs/plans/claude-agents.md`) is a concrete reason to keep it. Say so in the section below, or delete it when the last PR ships.

Skip this step entirely when base-branch is not `main` (e.g. merging into a long-lived feature/integration branch, where plans may still be useful to the next PR in the chain).

### 3b. Post-merge actions

If `docs/learnings/aspire-deploy-cutover.md` exists on the branch and base-branch is `main`, the PR carries the move from `azd` to `aspire deploy`. Read `references/post-merge-actions.md` and add its **📋 Post-merge Actions** section to the review and the PR description. Otherwise skip.

### 3c. Check the security policy (main only)

Only when **base-branch is `main`** (or was left as the default): read `SECURITY.md` and check it against the branch.

- **Scope** names every site and API we run. A new domain or public app on this branch belongs there.
- **Out of scope** names the outside services we use. Add any new one.
- **Contact routes** still work: run `gh api repos/{owner}/{repo}/private-vulnerability-reporting` (expect `enabled: true`), and ask the user to confirm the email address is still read.
- **Timelines** are promises made in the association's name. Ask the user whether they can still be met.

A missing file, a wrong scope or a dead contact route is ⚠️ Should Fix. Do not change the policy's promises without the user's approval.

### 3d. Check the Software's side of `/legacy` (main only)

Only when **base-branch is `main`** (or was left as the default). This is a safety net: a route change that ships without its `nebamgmt-v3` change usually means a hotfix.

The Software is `bowlneba/nebamgmt-v3`, checked out at `../nebamgmt-v3`. **Look in the branch checked out there now, as it is on disk**: the work may not be committed, pushed or merged yet. Only read it. Do not switch branches, pull or change anything.

Start by noting what you are reading: `git -C ../nebamgmt-v3 status -sb` (branch, ahead or behind, uncommitted files).

1. **What this branch changes.** Run `git diff <base-branch>...HEAD -- src/Neba.Api/Legacy/`. List each route added, removed or changed. Changed includes the path, verb, request body, auth and response codes, and work that now needs a call from a place in the Software that does not call today.
2. **Full comparison, even with an empty diff.**

   ```
   grep -rhoE 'Map(Get|Post|Put|Patch|Delete)\("[^"]+"' src/Neba.Api/Legacy
   git -C ../nebamgmt-v3 grep --untracked -ohE '"/legacy/[^"]+"' -- '*WebsiteSyncAdapter.cs'
   ```

   Website routes sit under the `/legacy` group, so most are written without the prefix.
3. **Find the matching Software change** in the checked-out branch.
4. **Check the wiring, not the name.** An adapter method is not enough. Find the code that calls it, at every place the action can happen, and check that the body it sends matches the website's request record.
5. **If something is missing or wrong, ask before you grade it.** Say what you found and which branch you read, and ask whether the work is somewhere else: another local branch, a worktree, a remote branch or PR, or another machine. Check where the user points, again read-only. Do not search other branches unasked.

| Finding | Level |
|---|---|
| New or changed route with no Software change anywhere the user points | 🚫 Blocker |
| Removed or renamed route that the Software still calls | 🚫 Blocker |
| Adapter method with no caller, a missed call site, or a body that does not match | 🚫 Blocker |
| Software calls a route the website does not have | 🚫 Blocker |
| Software change exists but is uncommitted, unpushed or not merged to its `main` | ⚠️ Should Fix |
| Website route nothing in the Software calls | ⚠️ Should Fix |

A route that a plan, go-live checklist or learning says is run by hand (such as `/legacy/tournaments/entry-count/sync`) needs no caller. Name it in the review and do not flag it.

Report the result in the **🔁 Software Sync** section (step 6). When the Software has work to merge or publish, say in which order the two deploy, and put that step in the PR description and `docs/go-live/vX.Y.Z.md` if the release has one. If `../nebamgmt-v3` is missing, say the check did not run. Do not report it as a pass.

### 3e. Check the ubiquitous language (main only)

Only when **base-branch is `main`** (or was left as the default): `docs/ubiquitous-language.md` must match what the release adds and changes. Run the `ubiquitous-language-review` skill, against `<base-branch>...HEAD`. Report its findings here rather than stopping to ask; change no files until the user says so.

That skill reads `Domain` folders. Also check the rest of the diff (commands, endpoints, jobs, contracts, pages, help docs) for:

- a new business term with no entry
- a changed rule, status or value whose entry still says the old thing
- wording such as "only", "not yet" or "a later feature" that this release made false
- a removed or renamed type, member or route the document still names

| Finding | Level |
|---|---|
| A term this release adds is missing, or an entry it changes is now wrong | 🚫 Blocker |
| An XML comment that disagrees with its entry, or a gap that predates the release | ⚠️ Should Fix |

Report the result in the **📖 Ubiquitous Language** section (step 6).

### 4. Run the reviewers in parallel

Read `.github/instructions/pull-request-review.instructions.md` only as far as you need to judge a disputed finding. The agents read it for their own layer. Every flag in the final review must trace to a rule in that file, CLAUDE.md, or `docs/learnings/`.

Pick agents from the step 1 file list and start them **in one message** so they run in parallel:

| Agent | Run when the diff has |
|---|---|
| `convention-reviewer` | always |
| `test-writer` (review mode) | always: checks every changed source file has a test and the test rules hold |
| `efcore` | anything under `Database/`, a migration, an `*Configuration.cs`, or an EF query change |
| `backend-api` | anything under `src/Neba.Api/Features/` or `src/Neba.Api.Contracts/` |
| `blazor-ui` | a `.razor`, `.razor.js`, or `Neba.Website.Server` change |
| `aspire` | anything under `src/Neba.AppHost/` or `aspire.config.json` |
| `devops` | anything under `.github/workflows/` or `.github/scripts/` |

Give each agent the same brief: "Review mode. Review only the changes in `git diff <base-branch>...HEAD`. Change no files. Report findings only, one per line: `path:line | rule | Blocker, Should Fix or Suggestion | one-line fix`. End with `Not checked:`." If the branch is checked out, say so; the agents run their greps against the working tree.

### 4b. Fresh-eyes critique and scope check

Run in the same message as step 4 when the diff has anything people will see: `.razor`, `.razor.css`, `docs/help/`, `docs/plans/mockups/`, a UI string, an email template, or release or issue text.

- Launch `fresh-critic` with the changed files and what they are judged on (the linked issue's acceptance, or the mockup). For UI, tell it to render light, dark and phone width. Do not pass it your own findings.
- Scope check yourself: compare `git diff <base-branch>...HEAD --name-only` against the linked issue or the user's ask. Name every changed file the ask does not explain. Unexplained files are ⚠️ Should Fix (split them out or justify them).
- If the diff has no visible output and nothing out of scope, skip this step and say so in the review.

### 4c. Release test review (main only, not a hotfix)

Run when **base-branch is `main`** (or was left as the default) and the current branch is not `hotfix/*`, such as `release/vX.Y.Z` going to `main`. This is the last test check before production. It covers everything the release changes, so do not skip it because each PR was already reviewed. Hotfixes use `/hotfix`.

The question is whether what the release adds has tests. The coverage percentage is for information: it gives an early score before the SonarCloud scan, and no number passes or fails the release.

1. **List what was added.** From the diff, list each new or changed behavior (endpoint, handler, domain rule, job, page or component, script) and the test that covers it, or "none".
2. **Get a coverage score.** Apply the `dotnet-test:dotnet-test-runner` skill. Run the whole .NET suite (unit and integration; integration needs Docker) with coverage in Cobertura format, writing to the scratchpad, and `npm test -- --coverage` for JavaScript. This is also the one full-suite run for the release. Report overall line and branch coverage and the figure for the changed source files, leaving out what `sonarcloud.yml` lists in `sonar.coverage.exclusions`, so it compares with SonarCloud's. Use uncovered lines to find behavior you missed in item 1.
3. **Review quality.** Apply the `dotnet-test:test-review` skill, one feature slice at a time:
   - Suite audit (anti-patterns and assertion quality) of the test files the release changes, plus the existing tests for changed source files.
   - Static test-gap analysis of the changed production code: would a test fail if this broke? Look hardest at auth, money, SSN/1099, migrations and data ports, and `/legacy`.
4. **Check E2E.** For each new or changed user flow, name the spec under `tests/e2e/` that covers it, or say there is none.

Ignore MSTest-specific advice (this repo uses xUnit v3 and Shouldly) and advice that conflicts with the Testing Requirements in CLAUDE.md. Change no tests here.

| Finding | Level |
|---|---|
| A failing test | 🚫 Blocker |
| Added or changed behavior with no test | 🚫 Blocker |
| Auth, money, SSN/1099, data-port or `/legacy` behavior that could break with no test failing | 🚫 Blocker |
| A test that cannot fail (no assertion, tautology, swallowed exception) | 🚫 Blocker if it is the only test of that behavior, else ⚠️ Should Fix |
| Behavior with a test that misses an important case, a flaky or weak test, a new user flow with no E2E spec | ⚠️ Should Fix |

Report the result in the **🧪 Release Test Review** section (step 6). If a part did not run (no Docker, plugin not installed, a slice not reviewed), say which. Do not report it as a pass.

### 5. Merge the findings

- Dedupe by file and line first, then by rule or wording. Two agents often report one issue in different words. Keep the clearer line and the more severe level.
- Map each finding into 🚫 Blockers, ⚠️ Should Fix and 💡 Suggestions below. Severity meanings:

| Level | Meaning |
|---|---|
| 🚫 **Blocker** | Violates a hard architectural rule, misses a required element (auth, error handling, test trait, a test for a changed source file), or risks security or correctness. Fix before opening the PR. |
| ⚠️ **Should Fix** | Clearly breaks a convention but is unlikely to fail at runtime (missing `DisplayName`, unsealed class). Fix unless there is a reason not to. |
| 💡 **Suggestion** | Nice to have; breaks no rule. |

- A new or changed source file with no test is a 🚫 Blocker. Name the file and say it has zero coverage.
- Collect every agent's `Not checked:` line. Report anything that matters under Suggestions as "not reviewed: ...", so a gap is visible.
- If an agent fails or returns nothing, say so in the review. Do not treat silence as a pass.
- Check the findings yourself before you report them. An agent can be wrong; if a finding contradicts the review instructions, drop it.

These stay in the skill because they are not layer work: `npm audit` (step 2), the plans and mockups cleanup (step 3), the README checks and follow-up review recommendations below, and the PR description.

**Follow-up review recommendations**

`code-review`, `security-review` and `performance-review` are separate slash commands. This skill only recommends them. Decide each on its own; a PR can warrant several or none. Triggers and skip rules: `references/follow-up-reviews.md`.

**Test quality (when the diff changes tests and step 4c does not apply)**
- If the `dotnet-test` plugin is installed, apply its `test-review` skill to the changed test files. Report findings under **⚠️ Should Fix** or **💡 Suggestions**. Ignore any MSTest-specific advice (this repo uses xUnit v3 and Shouldly) and any advice that conflicts with the Testing Requirements in CLAUDE.md. If the plugin is not installed, skip this check.

**README**
- [ ] `README.md`'s Project Structure reflects any new/removed top-level `Features/{Feature}` folders, projects, or render-mode changes
- [ ] `README.md`'s Technology Stack reflects any new/removed package that changes what's user-visible (new datastore, new client library, new background job engine, etc.) — not every `Directory.Packages.props` bump, just ones that change the stack story
- [ ] `README.md`'s Implementation Plan checkboxes reflect features this PR completes or starts (check off finished items, leave partial work unchecked)

### 6. Present the review

Structure the review as:

---

## Pre-PR Review

### 🚫 Blockers
[List each blocker with file link and rule. If none: "None."]

### ⚠️ Should Fix
[List each should-fix item with file link and rule. If none: "None."]

### 💡 Suggestions
[List each suggestion. If none: "None."]

### 📐 Plans & Mockups
[Only present when base-branch is `main`. List each file/folder under `docs/plans/` deleted in step 3, and each one kept along with its stated reason. If step 3 found nothing under `docs/plans/`, omit this section entirely.]

### 🔁 Software Sync
[Only present when base-branch is `main`. One line per `/legacy` route added, removed or changed: the `nebamgmt-v3` branch read, and the change's state (merged, not merged, uncommitted, missing). Add any mismatch from the full comparison, and the deploy order. If all is well: "No `/legacy` changes; routes match."]

### 📖 Ubiquitous Language
[Only present when base-branch is `main`. Terms added or changed by the release and whether the document matches, with the findings themselves in the levels above. If all is well: "Up to date."]

### 🧐 Fresh-eyes Critique & Scope
[`fresh-critic` findings merged into the levels above, its `Could not check:` line, and any files outside the ask. If step 4b was skipped, say why.]

### 🧪 Release Test Review
[Only present when step 4c applies. Test totals (passed, failed, skipped), added behaviors with no test, the coverage score (overall and changed code), E2E flows with no spec, what did not run, and a one-line verdict: ready for production or not. The findings themselves go in the levels above.]

### 📋 Post-merge Actions
[Only present when step 3b applies. The unticked checklists from `docs/learnings/aspire-deploy-cutover.md`, with a note on which items you checked and which need the user. Otherwise omit this section.]

### 📄 README Updates
[List each stale/missing spot in README.md found via the **README** checklist above, with the proposed change. If none: "None — README is current."]

### 🔍 Recommended Follow-up Reviews
[For each of Code Review, Security Review, and Performance Review: state **Recommended** or **Not recommended**, then one to two sentences of reasoning tied to the matching bullet in the **Follow-up review recommendations** checklist above — name the specific file(s)/pattern(s) that triggered (or didn't trigger) the call. For each recommended one, name the exact command to run (e.g. `/code-review high`, `/security-review`, `/performance-review`).]

### ✅ Looks Good
[Brief note on what was done well or what was verified clean.]

---

Write this review verbatim to `pr-review.md` at the repo root (overwrite if it already exists) so it's available for reference when addressing the findings later. Then show the same content in the chat response.

Ask the user: **"Ready to generate the PR description, or would you like to address any of these first?"**

### 7. Apply README updates

If step 6 found any README Updates, apply them directly to `README.md` now (unless the user said they'd handle findings themselves) — these are typically small, mechanical (a checkbox, a stack line, a folder in the structure diagram) and don't warrant a separate round-trip. Show a brief summary of what changed. Skip this step entirely if the README Updates list was empty.

### 8. Generate the PR description

After the user confirms, read `references/pr-description-format.md` for the template and the writing rules. Output the description in a fenced markdown block so the user can copy it. Add no co-author or AI attribution line.

## Gotchas

- `npm audit` always runs, even when no `package.json` changed: an advisory can land upstream. Never run `npm audit fix --force`, and regenerate any lockfile change on Linux, not macOS.
- Delete `docs/plans/` files before a merge to `main` unless the plan spans several PRs. Say which you kept and why.
- A changed source file with no test is a Blocker. Name the file.
- Visible output (UI, help docs, emails) gets a `fresh-critic` pass in step 4b. Cap it at two rounds.
- An agent that returns nothing is not a pass. Say so in the review.
- Drop any agent finding that contradicts `.github/instructions/pull-request-review.instructions.md`.
- A release to `main` gets the step 4c test review, even when every PR in it was reviewed.
- Check `docs/ubiquitous-language.md` against the whole release on every merge to `main`, not only the `Domain` folders.
- Check `/legacy` against `nebamgmt-v3` on every merge to `main`. A check that could not run is not a pass.
