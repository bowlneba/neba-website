# Critique

Run a fresh-eyes critique of the work just finished, then fix it. Target: `$ARGUMENTS` (default: everything changed on this branch that people will see, from `git diff --name-only` plus any screenshots or text you produced this session).

1. Treat what you built as a first draft. State in one line what it will be judged on.
2. Launch the `fresh-critic` agent with the artifact and those criteria. Do not pass it your reasoning or your own list of known issues.
3. Fix every Blocker and Should-fix finding. Skip nits unless they are one-line fixes.
4. Do one more round only if round one found a Blocker. Two rounds max.
5. Finish with: what is still weak, and what you could not check.
