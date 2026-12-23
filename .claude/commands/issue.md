# Issue

Turn an idea, pasted text or attachment into a GitHub issue. Input: `$ARGUMENTS`.

Scope: produce the issue only. Do not create a branch, write code, or commit prep files. Attach any mockups or documents to the issue, not to a branch.

1. Read every attachment directly (PDFs, screenshots). List anything that disagrees between sources.
2. Draft in business language: the problem, who is affected, what done looks like, then open questions as a numbered list of business questions. No class names or implementation detail unless asked.
3. Check existing labels, issue types and milestones with `gh` (read-only). Pick them yourself: milestone is the current release in progress unless the text says otherwise. Say what you chose and why in one line.
4. Search open issues for duplicates or an umbrella issue to link.
5. Show the draft and the chosen labels and milestone. Create the issue only after the user says go, then apply labels and milestone in the same step so no follow-up turn is needed.
