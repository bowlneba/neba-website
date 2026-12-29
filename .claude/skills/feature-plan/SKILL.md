---
name: feature-plan
description: Produce a two-phase (API, then UI) implementation plan for a new feature as a markdown file an agent can implement from in a fresh session with nothing else. Reviews the repo for existing related code, asks clarifying questions, then drafts a functional-level plan followed by a code-level plan per phase, pausing for confirmation at each stage, and ends with a commit plan and an implementation guide. Not for writing feature code, a /legacy sync action (backdoor-feature) or a small single-layer change. Usage: /feature-plan <feature description>
---

Turn a feature description into `docs/plans/{feature-name}.md` — a plan detailed enough to code from, built up in confirmed stages rather than dumped in one shot. The finished file must work for an agent that starts a fresh session with only the file: it must not depend on this chat, on memory, on agent output files in temp folders, or on the order things were discussed.

## Arguments

- **description** — free-text description of the feature. If missing or too vague to scope (no clear entity/behavior), ask the user before doing anything else.

## Ground rules

- **Always two phases, in order: Phase 1 = API, Phase 2 = UI.** Even if the description sounds UI-only or API-only, still frame the plan this way — note explicitly in Phase 2 if there's genuinely no UI work, rather than skipping the phase heading.
- **Always these stages, gated on confirmation**, in order:
  1. NFR checkpoint — critical/high-stakes features only, skipped otherwise
  2. Permission/role determination
  3. UI flow sketch (lightweight) — skipped only if the feature has no UI surface
  4. Phase 1 functional draft
  5. Phase 1 code draft
  6. Phase 2 functional draft
  7. Phase 2 UI mockups (HTML) — skipped only if Step 9 concluded there is genuinely no UI surface
  8. Phase 2 code draft
  9. Commit plan (Step 12)
  10. Implementation guide and handoff check (Step 13)
  Do not start a stage until the user has confirmed the previous one. "Confirmed" means an explicit yes/approval — proceeding on silence or an unrelated reply is not a confirmation.
- **Permissions/roles are decided before any route is drafted, and UI flow is sketched before any route is drafted.** Phase 1's routes exist to serve real screens/actions and a settled authorization model — not the other way around. This does not relax the API/UI phase order below: the *plan document* still presents Phase 1 (API) before Phase 2 (UI); only the lightweight flow/permission discovery happens early, ahead of both phases' drafts.
- **Pragmatism guardrail**: the UI flow sketch determines *which* endpoints exist and what each returns — never their shape. Every endpoint still has to stand on its own as a coherent REST resource per CLAUDE.md's API conventions. No UI-specific response DTOs, no one-endpoint-per-screen-widget. If a screen wants data from multiple resources, prefer multiple calls or reuse-and-project-down (per the "Lightweight Collection Projections" convention in `docs/learnings/backend.md`) over a bespoke aggregate endpoint built just for that screen. If screen convenience and REST cleanliness genuinely pull in different directions, flag the tension to the user rather than silently resolving it either way.
- **A "functional" draft describes changes at the level of: what files get created/edited, what each does, and why** — no method bodies, no full class listings. Think PR-description depth, not diff depth.
- **A "code" draft shows the actual code changes** — real class/method signatures, real field names, real routes, close enough to paste into the editor and adjust. It replaces the functional bullets for that phase in the markdown file, it doesn't just append below them.
- **The plan file's full skeleton — both phase headings, all four stage placeholders — is written on first creation** (Step 5, before any content is drafted), not built up heading-by-heading as stages are confirmed. From then on the file is updated incrementally in place: each stage replaces its own section's placeholder/prior content, so `docs/plans/{feature-name}.md` always reflects the latest confirmed + in-progress state if the session is interrupted, and the reader can see the shape of the whole plan (including not-yet-drafted phases) from the first write onward.
- This skill produces a plan. It does not write feature code, run `dotnet build`, or create branches — that happens afterward, driven by the user from the finished markdown file. A docs change the user asks for during planning (the ubiquitous language, say) can go through the `docs` agent; list it in the commit plan as its own commit.
- **The plan stands alone.** A future agent will not see this conversation. Anything it needs is in the file: decisions with their reasons, the rules that override older text, the order to work in, and what is still unverified. Never leave a path to a temp or tool-output file, an agent id, "as discussed" or "see above" in the plan. Write names, not pointers to the chat.
- **Record departures from the source text.** When the confirmed design differs from the ticket, the ubiquitous-language doc or an earlier plan, write it under "Decisions locked in during scoping" with the date, a one-line reason and the word *supersedes* (for example "supersedes #259's flag"). The older text stays in the world, and an agent will find it.
- **Patch the drafts when a decision changes.** If a decision changes after a draft exists (a renamed term, a changed type, a dropped feature), grep the plan for the old name and fix the code and prose where it appears. A note that says "this overrides the code below" is a last resort for conflicts too large to rewrite, and it must say which commit applies it. Step 13 checks this.
- **Implementation lands as logical commits, never one large commit.** The plan carries a `## Commit plan` (Step 12). Implementation happens in a clean session that works from the plan file and does every commit itself, **with no subagents**: it commits as soon as that commit's changes are done and its build and tests pass, instead of saving everything for the end.

## Agent routing

**Agents are for planning only.** Layer agents draft their own sections of the plan. They never implement it: the plan names no agent in its commit plan or implementation guide, because it must already hold what an agent would have known. The main session coordinates: subagents do not run the stage gates, and your confirmations stay here.

| The feature has... | Agent |
|---|---|
| New or changed table, column, index, migration, query shape | `efcore` |
| New endpoint, handler, validator, domain type, cache descriptor | `backend-api` |
| New page or component | `blazor-ui` |
| Any new logic (test list, factories, e2e mock changes) | `test-writer` |
| A new resource, container or setting in the AppHost, or a stack that will not start | `aspire` |
| A dependency between two of the above (new table plus endpoint) | Start with `efcore`, pass its entity shape to `backend-api` |

Rules for every call:

- **Draft only.** Tell the agent: "Planning only. Change no files. Return the draft as text." The agent returns text and the main session writes the plan file. Agents never write to it.
- **Run independent drafts in parallel** (one message, several agents). Run dependent ones in order.
- **The main session merges.** Resolve overlap, check the drafts agree (an entity shape `backend-api` assumes must match what `efcore` returned), and show the user one draft, not one per agent.
- **Open design choices come back as options.** If an agent returns a question instead of a draft (`backend-api` does this by design), put it to the user with `AskUserQuestion` before you go on. Do not pick for them.
- For a small feature that touches one layer, one agent or none is fine. Do not call an agent for ceremony.
- **Large drafts.** An agent's draft can exceed the inline limit and arrive as a saved file. Read its heading list and its notes first, then merge it into the plan with a script rather than by hand. Demote its headings so each layer has stable, unique labels (for example `### Database layer`, `### API layer`, `### Code draft`, with `####` sections inside). Keep the agent's own "plan versus code" and "not checked" notes, merged into the phase's notes. Never leave the temp path in the plan.

## Step 1 — Scope and clarify

Read the feature description. Before touching the repo, identify anything genuinely ambiguous: which existing feature/domain it extends vs. a new one, what entities/aggregates are involved, whether it needs new authorization policies, whether it's read-only (query) or mutating (command), and any UI surface implied (new page vs. addition to an existing page).

Do a first-pass skim (not the full targeted review below — just enough to ask informed questions) of:
- `docs/architecture/backend.md` and `docs/architecture/blazor.md` for relevant existing patterns
- `src/Neba.Api/Features/` folder names, to see if this feature extends an existing domain or needs a new one

Also determine whether this feature is **critical/high-stakes** — it handles money, PII beyond what's already covered by the existing redaction taxonomy, is a compliance/legal requirement, or a failure would have an outsized blast radius (data loss, a broken season/tournament result, an integration another team depends on). If it's not obvious from the description, ask directly via `AskUserQuestion` rather than guessing — this determines whether Step 2 runs. Default to "not critical" when genuinely unclear; routine CRUD additions to an existing feature are not critical by default.

Then use `AskUserQuestion` for anything else still unresolved (max 4 questions at a time, mark a recommended default when there is an obvious one from repo conventions — the criticality question above can share a batch with these). Do not ask questions the repo already answers unambiguously (e.g. don't ask "should commands return ErrorOr<T>?" — CLAUDE.md already says yes). Skip the non-criticality questions entirely if the description is already unambiguous.

## Step 2 — NFR checkpoint (critical features only)

Skip this step (and say so) if Step 1 found the feature not critical. Otherwise read `references/nfr-checkpoint.md`: it lists the five per-feature NFRs to cover (performance, concurrency, security sensitivity, availability, retention) and the question to ask. Do not proceed until the user confirms. Record the confirmed targets under "Decisions locked in during scoping", and let each one drive a visible decision in the drafts.

## Step 3 — Targeted repository review

Scope the review to what this feature plausibly touches — do not scan the whole repo. For a large feature, ask `Explore` to survey the related code and return the conclusion; for a small one, use direct `grep`/`find`. Look at:

- The specific `Features/{Domain}/` folder(s) implicated by the feature, if they exist — read the domain model, existing commands/queries, and endpoint group.
- One or two **similar existing features** as a structural reference (e.g. a feature with a similar CRUD shape, similar authorization pattern, or similar UI list/detail/create flow) — pick by resemblance to what's being built, not by proximity in the folder tree.
- `src/Neba.Api.Contracts/` for existing response/request shapes that might be reused per the "Lightweight Collection Projections" convention in `docs/learnings/backend.md` (reuse-and-project-down over a parallel endpoint).
- `src/Neba.Website.Server/` for existing pages/components in the same area, if Phase 2 is expected to extend an existing page rather than create a new one.
- `docs/policies/README.md` if the feature implies a new or existing authorization policy.
- **The Software (`nebamgmt-v3`), whenever the user mentions the Software, the legacy database or one of its tables.** See below.

### Reviewing the Software

The Software is the WinForms app in `/Users/kippermand/Projects/bowlneba/nebamgmt-v3` (read only: never edit it from here). When the feature touches it, review the parts in scope before asking design questions, because its behavior often changes the design. Find out:

- **Structure:** the table and entity (`Data/NEBA.Data/NEBADataModel.edmx.sql` and the entity class), with column types, nullability, foreign keys, cascade deletes and missing unique rules. Say which facts come from the schema script and were not checked on the live database.
- **Behavior:** every path that creates, changes or deletes the record, including indirect ones (a cascade, a cleanup when a tournament completes, a merge script, a batch job). Follow step 2 of `.claude/skills/backdoor-feature/SKILL.md`.
- **Existing calls to the website:** what `Common/NEBA.Common/Adapters/WebsiteSyncAdapter.cs` already sends for these paths, and what is missing.
- **Gaps:** what the feature needs that the Software does not store or cannot tell us.

Tell the user what you found in plain terms before the first draft. Example: for check-ins (#309), this review showed that unpaid reservations share the table, that completing a tournament deletes them, and that deleting a membership also deletes its check-in with no call for it.

If the Software must change, the plan needs a Software prompt (Step 8).

Keep this focused — a handful of targeted lookups, not an exhaustive audit. The goal is to know what already exists so the plan proposes extending it, not duplicating it.

If this brings Software data to the website, read `docs/architecture/stats-sources.md`. For each figure it unblocks: add a website reader and flag, compare, and switch in the same change, or record in that file why not.

## Step 4 — Permission/role determination

Before scoping any routes, settle who can do this. Check `docs/policies/README.md` and the existing role set for a fit:

- Does an existing authorization policy already cover this action? If so, which role(s) hold it — reuse it, don't create a near-duplicate.
- If no existing policy fits, does the action belong on an **existing role**, or does its scope call for a **new role**? Don't default to bolting a new permission onto the nearest existing role just because it's convenient — check whether the people who should get this permission are actually the same set of people who hold any existing role. The `Journalist` role (introduced for article-authoring permissions) is the precedent: a new role was warranted because "can write articles" wasn't a good fit for any existing role's scope, not because a new table was easy to add.
- **Webmaster holds nearly everything Admin does.** Grant each new permission to Webmaster as well as Admin (Admin gets all of them through `Permissions.List`; Webmaster needs an explicit entry in `SecurityRoleSeeder`). List Webmaster in every permission table. Propose Admin-only only as a question for the user, never as a default.
- If it's genuinely ambiguous, ask via `AskUserQuestion` rather than deciding silently — this is exactly the kind of call that's the user's to make, not a repo convention to infer.

Record the decision (policy name — new or existing; role(s) it's granted to; whether a new role was introduced and why) so it can be captured under "Decisions locked in during scoping" in Step 6.

Do not proceed until the user has confirmed the permission/role decision.

## Step 5 — UI flow sketch (lightweight)

Skip this step entirely (and say so) if the feature has no UI surface at all — a pure API/background feature.

Before drafting any Phase 1 routes, sketch the flow at a lightweight level — not the HTML mockups from Step 9, just enough to know what the API needs to support:

- What screen(s)/state(s) are involved, in what order.
- What action(s) the user takes on each screen.
- What data each screen needs, and when (on load vs. after an action).

A bullet list or short numbered flow is enough here — no HTML, no visual design. Show it in chat and ask: **"Does this flow look right? I'll use it to figure out what API routes Phase 1 needs."**

Do not proceed until confirmed. Once confirmed, use it to inform (not dictate) the Phase 1 functional draft — apply the pragmatism guardrail above when translating a screen's data needs into actual endpoints.

## Step 6 — Initialize the plan file

Before drafting any content, create `docs/plans/{feature-name}.md` (kebab-case the feature name from the description; create `docs/plans/` if it doesn't exist) with the full skeleton for both phases:

```markdown
# {Feature Title}

{One- or two-sentence restatement of what the feature does.}

## Implementing this plan

*(Written in Step 13.)*

## Phase 1: API

*(Not yet drafted.)*

## Phase 2: UI

*(Not yet drafted.)*

## Commit plan

*(Not yet drafted.)*
```

If Step 1/Step 2 (if run)/Step 3/Step 4/Step 5 surfaced decisions, assumptions, or things the user explicitly ruled in/out while scoping — including the NFR targets from Step 2, the permission/role decision from Step 4, and the confirmed flow from Step 5 — capture them under a short `## Decisions locked in during scoping` section between the title and `## Phase 1` — this is where cross-phase context that isn't specific to either phase belongs, so it doesn't get lost or duplicated across both phase sections. Date each decision made after the first draft, and mark every departure from the source ticket or doc with *supersedes* (see the ground rules). Decisions that an agent's draft proposed and the user accepted by default belong here too, under a "defaults taken" bullet the user can correct.

## Step 7 — Phase 1 functional draft (API)

Draft, at functional level:
- New files to create (path + one-line purpose each), following the use-case folder structure (Endpoint + Summary + Validator + Command/Query + Handler) per CLAUDE.md's API Endpoint Checklist.
- Existing files to edit (path + what changes and why).
- Domain layer changes, if any — new aggregate/entity/value object, or a new method on an existing aggregate — framed per the "Always-Valid Entities and Aggregate Assignment" and "Aggregate Invariants Requiring Cross-Aggregate Data" sections of `docs/learnings/domain-design.md` (call out explicitly whether a new invariant needs cross-aggregate data passed in as a parameter).
- Database schema changes, if any (table/column additions, migration needed).
- Authorization approach (policy name, new or existing).
- Test factories needed (new types always need one, per CLAUDE.md).
- Anything this phase deliberately defers to Phase 2 or out of scope entirely.
- If the Software must change: each place in `nebamgmt-v3` that needs a new or changed call, and when it fires.
- If Step 2 ran: how each confirmed NFR target is satisfied here — e.g. the query is listed as an `ICachedQuery` because of the performance target, a concurrency token is added to the aggregate because of the concurrency target, a new `[PrivateData]` classification is applied because of the security target. Don't restate the targets — show the concrete decision each one produced.

**Who drafts what** (see Agent routing): ask `efcore` for any table, configuration, migration or query shape, and `backend-api` for endpoints, handlers, validators and domain types. If the feature has both, run `efcore` first and pass its entity shape to `backend-api`. Ask `test-writer` for the test list: one line per commit-sized group, with the factories and any e2e mock change. Merge the drafts into the one functional breakdown below. Add `aspire` only if the AppHost changes.

If `vsa-ddd`, `dotnet-aspnet-core`, or `dotnet-entity-framework-core` skills are relevant to decisions being made in this draft (e.g. aggregate boundaries, EF Core modeling choices), invoke them to inform the draft rather than guessing at conventions — don't just cite them by name without applying what they say. The agents already preload the ones they need.

Replace the `*(Not yet drafted.)*` placeholder under `## Phase 1: API` (written in Step 6) with this draft, structured as a checklist-style breakdown by layer (Domain / Handlers / Database / Endpoints / Contracts / Tests), mirroring the "What Changed" layer grouping used in `pull-request-prep`.

Show the same content in chat and ask: **"Does this functional breakdown for Phase 1 look right, or should anything change before I draft the actual code?"**

Do not proceed until confirmed.

## Step 8 — Phase 1 code draft (API)

Once Step 7 is confirmed, expand each item in the Phase 1 section into actual code: real class/record signatures, method bodies where the logic isn't obvious boilerplate, route strings, validator rules, and factory method signatures (handlers register by scanning, so there are no DI snippets). Send each layer's items back to the agent that drafted them (still planning only, text back) and merge the results. Use the patterns and templates in the `new-endpoint` and `vsa-ddd` skills as the baseline shape, adapted to this feature's actual types and rules — don't reproduce their placeholder syntax verbatim.

Replace the Step 7 functional bullets in `docs/plans/{feature-name}.md` under `## Phase 1: API` with this code-level detail (keep the layer-grouped structure, but each item is now a fenced code block instead of a one-line bullet).

**If the Software must change**, also write a `## Prompt for the Software (nebamgmt-v3)` section, after `## Phase 2: UI` in the plan. It is pasted into a new session in that repo, so it must stand alone. Include the goal, each route with its request body, every call site (file, method, and "after the save succeeds"), the `WebsiteSyncAdapter` methods to add, paths that need no call and why, tests, release order (the website deploys first), and open items to check rather than assume. Follow steps 5 and 6 of `.claude/skills/backdoor-feature/SKILL.md`. If the Software was reviewed but needs no change, say so in the plan.

Show the update in chat and ask: **"Does the Phase 1 code look right? Once you confirm, I'll move on to Phase 2 (UI)."**

Do not proceed until confirmed.

## Step 9 — Phase 2 functional draft (UI)

Same shape as Step 7, but for the Blazor side. The screens/actions/data needs were already sketched and confirmed in Step 5's flow — this step fleshes that flow out into concrete files and components, it doesn't re-litigate what the flow is:
- New pages/components to create (path, route if a page, one-line purpose).
- Existing pages/components to edit.
- New `I{Domain}Api` Refit method(s) needed (should already exist from Phase 1's Contracts work — reference, don't redesign).
- State/dirty-tracking needs — call out explicitly if `DirtyFormGuard` applies (per "Dirty Form Guard" in `docs/learnings/blazor-ui.md`) for any new data-entry form.
- `<PageTitle>` requirement and render mode, per "Page Titles" in `docs/learnings/blazor-ui.md`.
- Any FAB / list-page entry point needed, per "List Page Add New Pattern" in `docs/learnings/blazor-ui.md`, if this feature adds a creatable list. For a page under `/management`, Create goes in the page header instead (`docs/architecture/management-portal.md`).
- Playwright/bUnit test needs, using the decision table in `docs/learnings/testing.md` ("E2E: when to add a Playwright spec"): bUnit for internal component logic, Playwright for real browser + HTTP flows.
- If the feature has no UI surface at all, state that explicitly here rather than fabricating one.

Ask `blazor-ui` to draft the pages and components, and `test-writer` for the bUnit and e2e test list, including `tests/e2e/mock-api/mock-api-server.ts` changes for any new Contracts field. Mockups (Step 10) stay in the main session. If the `dotnet-blazor` plugin skills (`plan-ui-change`, `author-component`, `coordinate-components`, `fetch-and-send-data`) or `docs/learnings/blazor-ui.md` are relevant to a decision in this draft, apply them rather than guessing. Where they disagree, the repo learnings win.

Replace the `*(Not yet drafted.)*` placeholder under `## Phase 2: UI` (written in Step 6) with this draft (same layer/checklist style, adapted to Blazor: Pages / Components / API Client / Tests).

Show it in chat and ask: **"Does this functional breakdown for Phase 2 look right, or should anything change before I draft the actual code?"**

Do not proceed until confirmed.

## Step 10 — Phase 2 UI mockups (HTML)

Skip this step (and say so) only if Step 9 found no real UI surface. Otherwise read `references/mockups.md`: invoke `frontend-design`, make one HTML mockup for a data-capture page and two or three for a data-display page, save them under `docs/plans/mockups/{feature-name}/` (not as Artifacts), and list them in the plan. Ask the user to confirm before Step 11.

## Step 11 — Phase 2 code draft (UI)

Once Step 10 is confirmed (or skipped, per Step 10's own condition), expand each item into actual `.razor`/`.razor.cs` code: markup, `@code` blocks, event handlers, DirtyFormGuard wiring if applicable, and the Refit client call. Use the confirmed mockup(s) as the source of truth for markup structure/classes/layout, adapted into Razor. `blazor-ui` drafts it (planning only, text back). Replace the Step 9 functional bullets under `## Phase 2: UI` with this code-level detail, same fenced-code-per-item structure as Step 8.

Show the update in chat and ask: **"Does the Phase 2 code look right? Once you confirm, I'll draft the commit plan."** Do not proceed until confirmed. (If Step 10 and Step 11 were skipped for lack of a UI, go to Step 12 once Step 9 is confirmed.)

## Step 12 — Commit plan

Replace the placeholder under `## Commit plan` with an ordered list of logical commits, so implementation never ends in one large commit:

- Each commit is one reviewable idea, named by its subject line in the repo's style (short, imperative, no prefix). Examples of a natural split: domain change and its tests; settings and DI; job and handler with tests; scheduling wired into existing handlers; migration with its backfill test.
- Order them so every commit builds and passes its own tests. A commit holds the code and the tests for it; do not put all tests in a final commit.
- Entries name no agent. A commit's subject keeps the repo's style (short, imperative, no prefix). The session that implements the plan does the work itself, so each entry's drafts must be complete enough to build from.
- Each entry lists the files it touches (from the Phase 1 and Phase 2 drafts) and a one-line body explaining why, not what.
- Order for safety, not only for building. Work that queues or calls something (events, jobs, a new GET the page makes) lands after the handler or endpoint it needs, so nothing runs against a missing piece. Shared test infrastructure that a later commit would break (an e2e mock, a factory, a strict-mock setup) is repaired or added first.
- Split a big idea into commits a reviewer can read: schema alone, pure functions alone, the aggregate, readers, jobs, endpoints, then each UI behavior.
- Put the plan file itself in the first commit, and list any unrelated edit (such as a skill or docs change) as its own commit.
- Commit messages end with the attribution lines the session gives for commits.
- The last entry is always `Run dotnet format`: run `dotnet format` at the repo root, then commit the files it changed, by name. This entry lists no files up front. If nothing changed, tick its box without committing. CI fails a pull request that is not formatted.

Show it in chat and ask: **"Does this commit plan look right? Once you confirm, I'll write the implementation guide and check the plan for a fresh session."** Do not proceed until confirmed.

## Step 12b — Fresh-eyes check on the plan and mockups

Before the handoff, run `/critique` on the plan file and the mockups. The critic checks that the plan is complete, every requirement is measurable, mockups match the plan text in light, dark and phone width, and nothing outside the ask crept in. Fix findings, one more round at most, then report what is still weak.

## Step 13 — Implementation guide and handoff check

Once the commit plan is confirmed, read `references/implementation-guide.md` and follow it: a consistency pass over the plan, the `## Implementing this plan` section, a paste-ready prompt for a fresh session, and the closing report. Step 13 is not optional.

## Gotchas

- A feature that mentions the Software or its database needs the Step 3 review of `nebamgmt-v3` first, and a Software prompt if that app must change.
- A plan that says "as discussed", "see above", or names a temp file or agent id fails the fresh-session test. Write names and reasons into the file.
- A decision that changes after a draft exists leaves the old name in the code blocks. Grep for the old name and fix it.
- Agents guess helper, extension and namespace names. Grep the riskiest ones before the plan is final.
- A new permission goes to Webmaster as well as Admin. Admin-only is a question for the user.
- Agents draft as text and change no files. The main session writes the plan and runs every gate.

## Rules

- Never skip a confirmation gate, even if the feature seems simple — a "looks good, go ahead" from the user still counts as confirmation, just don't assume it without asking.
- Never write Phase 2 content before Phase 1 is fully confirmed (both stages), even if the user's description leads with UI details — reorder into the plan's fixed phase order regardless of how the request was phrased.
- If repo review in Step 3 surfaces an existing, reusable piece (a query, a component, a contract type) that the feature could extend instead of duplicating, propose reusing it in the functional draft rather than silently planning a duplicate — flag the choice to the user if it's not obvious which is better.
- If the user requests changes at a confirmation gate, update that stage's section in the plan file and re-show it before moving on — don't silently fold unconfirmed changes into the next stage.
- During implementation, follow the `## Commit plan` in order and do the work in that session, with no subagents. Run the build and that commit's tests, then stage only that commit's files by name (never `git add -A`) and commit before starting the next. If the work drifts from the plan, update the plan's commit list rather than merging commits. Commit only when the user has asked to implement (or to commit).
- The plan file is the deliverable of this skill. Don't create additional scratch files for it — everything lives in the one `docs/plans/{feature-name}.md` (plus `docs/plans/mockups/{feature-name}/` when there are mockups), updated in place stage by stage. Scripts and agent output you use to build it stay in the scratchpad and never appear in the plan.
- Step 13 is not optional. A plan with no implementation guide is unfinished, however good the drafts are.
