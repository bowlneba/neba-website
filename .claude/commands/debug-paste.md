# Debug from pasted output

The user pasted logs, console or curl output: `$ARGUMENTS`.

1. Find the cause from the paste plus the code. Don't ask for more output you can get yourself (run it, read logs, use `gh run view --log-failed`).
2. If you truly need one more command run on the user's machine, give the exact command and everything you want from its output in one message, not one probe per turn.
3. Fix with the smallest change. Per CLAUDE.md, a bug gets a failing test first. Run only the affected tests once.
