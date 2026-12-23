# Start work

Intake for any feature, fix or change, so the first message becomes the full problem. Input: `$ARGUMENTS` (issue number, text, attachments).

1. Read the issue and every attachment directly. List anything that disagrees between sources.
2. Write back, in at most 6 lines: the goal, what it will be judged on, how you will check yourself (which tests once, which page rendered), what stays unchanged, and what is out of scope.
3. Ask a question only if the answer changes the goal or cannot be found in the issue, code or docs. Otherwise state your assumption and go.
4. If the input points at a plan file under `docs/plans/` (from `/feature-plan`), the plan is the full problem: skip re-planning and intake questions, read only its "Implementing this plan" section first, and follow its per-commit procedure (it overrides step 6 below only for how commits are made; the PR steps at the end still apply). Otherwise pick the path: ticket or plan only -> `/issue` or `/feature-plan`; new page -> `/new-blazor-page`; new endpoint -> `/new-endpoint`; bug -> failing test first (CLAUDE.md Bug Fixing); anything else -> just build it.
5. Branch off the release branch named in the issue's milestone, not `main`.
6. Finish with `/pull-request-prep <release branch>`, then `/create-pull-request <release branch>`.
