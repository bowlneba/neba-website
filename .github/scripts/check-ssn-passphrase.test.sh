#!/usr/bin/env bash
# Tests check-ssn-passphrase.sh with made-up values.
set -euo pipefail

script="$(dirname "${BASH_SOURCE[0]}")/check-ssn-passphrase.sh"
failures=0

fail() {
  local message="$1"
  echo "FAIL: $message" >&2
  failures=$((failures + 1))
}

expect_pass() {
  local name="$1" value="$2"
  LEGACY_SSN_PASSPHRASE="$value" "$script" > /dev/null 2>&1 || fail "$name: expected success"
}

expect_failure() {
  local name="$1" value="$2" output
  if output="$(LEGACY_SSN_PASSPHRASE="$value" "$script" 2>&1)"; then
    fail "$name: expected failure"
  elif [[ -n "${value//[[:space:]]/}" && "$output" == *"${value//[[:space:]]/}"* ]]; then
    fail "$name: the output shows the value"
  fi
}

expect_pass "no whitespace" "made-up+passphrase/123="
expect_failure "empty" ""
expect_failure "inner space" "made up"
expect_failure "leading space" " made-up"
expect_failure "trailing newline" $'made-up\n'
expect_failure "tab" $'made\tup'

[[ "$failures" -eq 0 ]] || exit 1
echo "check-ssn-passphrase.sh: all tests passed."
