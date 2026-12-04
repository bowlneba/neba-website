#!/usr/bin/env bash
# Tests for block-secrets.sh. Run it on macOS too: its sed treats bytes that are not UTF-8 differently from Linux's.
set -euo pipefail

hook="$(cd "$(dirname "$0")" && pwd)/block-secrets.sh"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
failures=0

# Built from parts so that this file does not itself match the patterns.
key="pass""word"
property="Pass""word"
verb="commit"

# new_repo <name>: an empty repository with one commit, left as the current directory.
new_repo() {
    mkdir -p "$work/$1"
    cd "$work/$1"
    git init -q .
    git -c user.email=test@example.com -c user.name=test -c core.hooksPath=/dev/null "$verb" -q --allow-empty -m start
}

# expect <exit code> <name> [command]
expect() {
    local want=$1 name=$2 command=${3:-"git $verb -m change"} got=0
    jq -n --arg command "$command" '{tool_input: {command: $command}}' \
        | LANG=en_US.UTF-8 LC_ALL= bash "$hook" >/dev/null 2>&1 || got=$?

    if [[ "$got" == "$want" ]]; then
        echo "ok - $name"
    else
        echo "not ok - $name (exit $got, wanted $want)"
        failures=$((failures + 1))
    fi
}

new_repo secret
printf '%s=hunter2\n' "$key" > settings.txt
expect 2 "a secret in a new file is blocked"
expect 0 "a command that does not commit is allowed" "git status"

new_repo binary
printf '%s=hunter2\n' "$key" > settings.txt
printf '\xff\xfe\x89PNG\xc3\x28\n' > image.bin
expect 2 "a secret beside a file that is not UTF-8 is blocked"

new_repo binary-only
printf '\xff\xfe\x89PNG\xc3\x28\n' > image.bin
expect 0 "a file that is not UTF-8 and holds no secret is allowed"

new_repo large
{
    printf '%s=hunter2\n' "$key"
    for ((i = 0; i < 20000; i++)); do printf 'filler line %s to push the diff past a pipe buffer\n' "$i"; done
} > big.txt
expect 2 "a secret at the start of a large diff is blocked"

new_repo placeholder
printf "CREATE LOGIN x WITH %s = N'<choose-one>';\n" "$property" > grants.sql
expect 0 "a placeholder in angle brackets is allowed"

new_repo reference
printf 'builder.%s = settings.Login.Value;\n' "$property" > Factory.cs
expect 0 "a property set from another property is allowed"

new_repo literal
printf 'builder.%s = "hunter2";\n' "$property" > Factory.cs
expect 2 "a property set from a literal is blocked"

new_repo broken
printf 'a\n' > locked.txt
chmod 000 locked.txt
expect 2 "a file the hook cannot read blocks the commit"
chmod 600 locked.txt

if ((failures > 0)); then
    echo "$failures failed" >&2
    exit 1
fi
