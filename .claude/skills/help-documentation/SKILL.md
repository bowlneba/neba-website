---
name: help-documentation
description: Generate or refresh the user help doc (docs/help/*.md) for a command, given its Command, CommandHandler, Query, QueryHandler, or Endpoint file. Regenerates screenshots via Playwright when a UI exists. Not for policy docs (policy-documentation) or the glossary (docs agent). Usage: /help-documentation <File>
---

Generate (or, on re-run, validate and update) the user-facing help doc for a single command/use-case, per [ADR-0007](../../../docs/adr/0007-in-repo-user-help-documentation.md). If the use case has a Blazor UI, also (re)generate its screenshots via the project's dedicated Playwright config.

## Arguments

- **File** — path or name of a Command, CommandHandler, Query, QueryHandler, or Endpoint file belonging to the use case (e.g. `DeleteArticleCommand.cs`, `DeleteArticleEndpoint.cs`, or just `DeleteArticle`). If omitted, ask the user which use case to document.

## Step 1 — Resolve the use-case folder and gather facts

Endpoints live in use-case folders at `src/Neba.Api/Features/{Feature}/{UseCase}/` (Endpoint + Summary + Validator + Command/Query + Handler, per `CLAUDE.md`). From whichever file the user gave, find the folder (`find src/Neba.Api/Features -type d -iname "*{UseCase}*"` if given just a name) and read every file in it. Extract:

- **Feature** — the parent folder name (e.g. `News`).
- **Use case / command name** — the folder name (e.g. `DeleteArticle`).
- **HTTP verb + route** — from the `Endpoint`'s `Configure()` (e.g. `Delete("{id}")` under `Group<NewsEndpointGroup>()`).
- **Authorization requirement** — from `Configure()`, exactly one of:
  - `Policies(Permissions.X.PolicyName)` → requires the single permission `X` via the dynamic `Permission:{value}` mechanism.
  - `Policies(Permissions.SomePolicyNameConstant)` where the constant isn't a `Permissions` instance's `.PolicyName` (e.g. a bespoke policy like `CanManageArticlesPolicyName`) → requires that named policy.
  - `Roles(...)` → requires one of the listed roles directly.
  - `AllowAnonymous()` → no prerequisite.
  - If none of these appear, stop and ask the user — do not guess at authorization.
- **Responses** — status codes from `Produces()`/`ProducesProblemDetails()` in `Configure()`, and any `ErrorOr` error cases the handler returns (for the Troubleshooting section).

## Step 2 — Resolve the prerequisites/policy reference

Read `docs/policies/README.md` ([ADR-0008](../../../docs/adr/0008-policy-documentation-structure.md)):

- **`Permission:{value}` requirement** → this is always covered by the generic `Permission:{value}` row. Name the specific permission in prose (e.g. "requires the `News.DeleteArticle` permission") and link to `docs/policies/README.md`. Do not expect or look for a per-permission file.
- **Named-policy requirement** → look for a row matching that policy name.
  - **Found** → link to its dedicated file if the row has one, otherwise link the README row directly.
  - **Not found** → this policy isn't documented yet. Note it in your final report and ask the user: *"`{PolicyName}` has no entry in docs/policies/README.md — want me to run the `policy-documentation` skill for it before finishing this doc?"* Do not write policy docs yourself — that's out of scope for this skill.
  - **Verify the policy is actually registered and enforced**, not just defined as a constant — grep `src/Neba.Api.Contracts/Security/PolicyExtensions.cs` (`AddNebaPolicies()`, called by both the API and the website), `SecurityConfiguration.cs` and `AccountConfiguration.cs` for an `AddPolicy(...)` call with that name, and grep the UI for a matching `<AuthorizeView Policy="...">`. If the constant exists in `Permission.cs` but there's no `AddPolicy(...)` registration and no `<AuthorizeView>`/`.Policies(...)` reference anywhere, the endpoint is almost certainly using something else to gate access — **re-check the endpoint's actual `Configure()` call**, don't assume the plausibly-named policy is the one in effect. (Example: `DeleteArticleEndpoint` gates on `Permissions.DeleteArticle.PolicyName`, not on `CanManageArticlesPolicyName`, which only controls who sees the article status badge. Trust the `Configure()`/`AuthorizeView` call sites, never a similarly-named constant.)
- **Roles requirement** → name the role(s) directly; still check `docs/policies/README.md` for a matching row and link it if one exists.
- **AllowAnonymous** → Prerequisites section states "None — open to all users."

## Step 3 — Determine whether a UI exists

The Refit API contract lives at `src/Neba.Api.Contracts/{Feature}/I{Feature}Api.cs`. Find the method whose route matches this use case (e.g. `DeleteArticleAsync` for `DELETE /news/{id}`).

Grep `src/Neba.Website.Server` and `src/Neba.Website.Client` for calls to that method (e.g. `grep -rn "DeleteArticleAsync(" src/Neba.Website.Server src/Neba.Website.Client`).

- **No call sites** → this is an API-only command. Skip to Step 6 (no-UI path).
- **One or more call sites** → a UI exists. For each `.razor`/`.razor.cs` file found, extract:
  - **Page route** — the `@page "..."` directive of the containing component (or its parent page, if the call is in a child component).
  - **Trigger element** — the button/link that invokes the action (look for the CSS class(es) on the clickable element and any `<AuthorizeView Policy="...">` wrapping it).
  - **Confirmation step** — check for a shared confirmation component (e.g. `ConfirmActionModal`) between the trigger and the actual API call. Note its title/message and confirm/cancel selectors.
  - **Post-action feedback** — toast calls (`ToastService.Show(...)`) and any `NavigationManager.NavigateTo(...)` redirect, for both success and failure paths.
  - If a call site is ambiguous (e.g. the method is called from a shared helper used in more than one unclear flow), ask the user to confirm the page/trigger rather than guessing.

`docs/help/delete-article.md` and `tests/e2e/docs-screenshots/delete-article.spec.ts` are the reference example for what this step should produce — read them if you want a concrete model of the target shape.

## Step 4 — Write or update `docs/help/{kebab-case-use-case-name}.md`

Convert the use-case name to kebab-case for the filename (e.g. `DeleteArticle` → `delete-article`).

**If the file does not exist**, create it with this structure (per ADR-0007):

1. `# {Title}` + one-line purpose.
2. `## Prerequisites` — per Step 2.
3. `## Steps` — numbered instructions per entry point found in Step 3 (one subsection per page/trigger if there's more than one way to invoke the action). Insert screenshot placeholders as `![{alt text}](images/{use-case-kebab}/{step-slug}.png)` at each meaningfully distinct UI state — name these paths to match what Step 5 will generate.
4. `## What happens after you confirm` (or an equivalent heading matching the action's nature) — success and failure feedback from Step 3.
5. `## Troubleshooting` — a table covering: no access (prerequisite not met), the failure toast/error path, and any other `ErrorOr` cases from Step 1.
6. `## Related` — links from Step 2, plus any adjacent help docs worth cross-referencing.

**If the file already exists**, read it fully, then reconcile section-by-section instead of rewriting wholesale:

- Prerequisites, route-derived facts, and screenshot filenames: **update to match current code** — these are verifiable, so stale values are bugs, not style choices.
- Steps prose, Troubleshooting entries, and other hand-written wording: **keep as-is unless it now contradicts what Step 1–3 found** (e.g. a button moved, a new failure mode was added, the confirmation dialog text changed). Only touch what's actually stale.
- If something in the existing doc can't be verified either way (e.g. a troubleshooting entry describing a scenario that isn't obviously derivable from the code), leave it and flag it in your final report rather than deleting it.

## Step 5 — Screenshots

With a UI (step 3 found call sites): read `references/screenshots.md`, write or update `tests/e2e/docs-screenshots/{use-case-kebab}.spec.ts` modeled on `delete-article.spec.ts`, and always run `npm run docs:screenshots -- tests/e2e/docs-screenshots/{use-case-kebab}.spec.ts` this pass. Report plainly if it fails and keep the old screenshots.

Without a UI: create no spec, run no screenshots, and add the "No screenshots were generated" note from the same file.

## Step 6 — Wire up the in-app help button

UI path only; skip it for an API-only command. Read `references/help-button.md`: add `<HelpButton DocName="{use-case-kebab}" />` to each page (inside the same `AuthorizeView` as the action), and register `HelpDocumentService` in every bUnit test that renders that page, then run the full `Neba.Website.Tests` suite.

## Step 7 — Report

Summarize:

- Whether the doc was created or updated, and which sections changed.
- Whether a UI was found, and if so, whether `docs:screenshots` ran and passed.
- If no UI was found, confirm no screenshot spec was created.
- Whether `HelpButton` was added or already present on each page from Step 3, and which bUnit test files got the `HelpDocumentService` DI registration added — and confirm the full `Neba.Website.Tests` suite was run and passed afterward.
- Any missing `docs/policies/` entry, and whether the user wants `policy-documentation` run next.
- Anything left unresolved for the user to confirm by hand (ambiguous call sites, troubleshooting entries that couldn't be verified, etc.).

## Rules and gotchas

- Never state an authorization requirement without confirming it against the actual `Configure()`/`AuthorizeView` call site — a plausibly-named `Permissions` constant is not proof it's wired up (see the `CanManageArticles` caution in Step 2).
- Never invent UI steps, selectors, or toast text — derive them from the actual `.razor`/`.razor.cs` source, and ask the user if a call site is ambiguous.
- Never run `docs:screenshots` for an API-only command.
- Never delete an existing doc's hand-written prose to "simplify" it — only replace what Step 1–3 can concretely verify as stale.
- Screenshot specs must default to non-mutating flows (cancel out of confirmations) unless the user explicitly asks for the completed-action state to be captured.
- Never add a `HelpButton` without also updating that page's bUnit test(s) to register `HelpDocumentService` — an unregistered dependency fails every test that renders the page, not just new ones.
