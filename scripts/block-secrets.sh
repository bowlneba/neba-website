#!/usr/bin/env bash
# PreToolUse hook: blocks `git commit` when the staged diff matches a secret pattern.
# Reads the Claude Code tool-call JSON from stdin. Exit 0 = allow, exit 2 = block (message fed back to Claude).
set -euo pipefail

input=$(cat)
command=$(printf '%s' "$input" | jq -r '.tool_input.command // empty')

# Word-boundary match on the `commit` subcommand so `git -C <path> commit ...`,
# `git --no-pager commit ...`, etc. are still caught (a plain substring check
# on "git commit" misses any flag inserted between `git` and `commit`).
if ! [[ "$command" =~ (^|[[:space:]])git([[:space:]]+[^[:space:]]+)*[[:space:]]+commit([[:space:]]|$) ]]; then
    exit 0
fi

# From here a commit is being made, so a failure of the scan itself must block it: only exit 2 does.
set -E
trap 'echo "Blocked: the secret scan failed." >&2; exit 2' ERR
# Read the diff as bytes: macOS sed stops at a binary file or other text that is not UTF-8.
export LC_ALL=C

exclude_paths=(
    ':(exclude,glob)**/appsettings.Development.json'
    ':(exclude,glob)**/launchSettings.json'
    # Legacy tests configure a fake API key for the /legacy filter.
    ':(exclude,glob)tests/**/Legacy/**'
)

# `git diff HEAD` (not `--cached`) so tracked-file changes are caught whether
# they're staged, unstaged, or about to be staged by this same command via
# `commit -a`/`--all` — a hook that only checked `--cached` would miss a
# secret added to a tracked file and committed with `git commit -am ...`.
staged=$(git diff HEAD --unified=0 -- . "${exclude_paths[@]}" || true)

# Also scan untracked files this command is about to add+commit in one shot
# (`git add newfile && git commit ...`) — at hook time they aren't staged
# yet, so `git diff` alone would never see their content.
while IFS= read -r path; do
    [[ -f "$path" ]] || continue
    if [[ "$path" == *"appsettings.Development.json" || "$path" == *"launchSettings.json" ]]; then
        continue
    fi
    if [[ "$path" == tests/*/Legacy/* ]]; then
        continue
    fi
    staged+=$'\n'"$(cat -- "$path")"
done < <(git ls-files --others --exclude-standard)

# Two forms that name no secret are removed before matching, and nothing else on their lines:
#  - an angle-bracket placeholder as the whole quoted value, as in the SQL grant scripts
#  - a C# property set from another object's property, ending the line
word='[Pp][Aa][Ss][Ss][Ww][Oo][Rr][Dd]'
staged=$(printf '%s' "$staged" | sed -E \
    -e "s/${word}[[:space:]]*=[[:space:]]*N?'<[A-Za-z0-9_-]+>'/allowed-placeholder/g" \
    -e 's/\.Passwor[d] = [a-z][A-Za-z0-9_]*(\.[A-Z][A-Za-z0-9_]*)+;[[:space:]]*$/.allowed-reference;/')

patterns=(
    'password\s*='
    'Server=.*;Password='
    # A key name followed by a literal value. A reference such as ${{ secrets.X }} or $KEY, or a
    # bare name with no assignment, is not a secret.
    'apikey["'"'"']?[[:space:]]*[:=][[:space:]]*["'"'"']?[^$"'"'"'[:space:]{]'
    'BEGIN (RSA )?PRIVATE KEY'
)

for pattern in "${patterns[@]}"; do
    # Not a pipe: grep -q stops at the first match, and with pipefail the broken pipe would read as no match.
    if grep -qiE "$pattern" <<<"$staged"; then
        {
            echo "Blocked: staged changes match secret pattern '$pattern'."
            echo "Move the value to user secrets or environment variables, then commit."
        } >&2
        exit 2
    fi
done

exit 0
