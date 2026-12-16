#!/usr/bin/env bash
# Tests check-taxbandits-secrets.sh with made-up values.
set -euo pipefail

script="$(dirname "${BASH_SOURCE[0]}")/check-taxbandits-secrets.sh"
names=(TAXBANDITS_CLIENT_ID TAXBANDITS_CLIENT_SECRET TAXBANDITS_USER_TOKEN TAXBANDITS_REFERENCE_ID)
failures=0

fail() {
  local message="$1"
  echo "FAIL: $message" >&2
  failures=$((failures + 1))
}

# Runs the script with every secret set to "made-up", except the one named, which gets the value given.
run_with() {
  local changed="$1" value="$2" name
  local settings=()

  for name in "${names[@]}"; do
    if [[ "$name" == "$changed" ]]; then
      settings+=("$name=$value")
    else
      settings+=("$name=made-up")
    fi
  done

  env "${settings[@]}" "$script" 2>&1
}

expect_failure() {
  local case="$1" changed="$2" value="$3" output
  if output="$(run_with "$changed" "$value")"; then
    fail "$changed $case: expected failure"
  elif [[ "$output" != *"$changed"* ]]; then
    fail "$changed $case: the output does not name the secret"
  elif [[ -n "${value//[[:space:]]/}" && "$output" == *"${value//[[:space:]]/}"* ]]; then
    fail "$changed $case: the output shows the value"
  fi
}

run_with none "" > /dev/null || fail "all set: expected success"

for name in "${names[@]}"; do
  expect_failure "empty" "$name" ""
  expect_failure "inner space" "$name" "secret value"
  expect_failure "trailing newline" "$name" $'secret\n'
done

[[ "$failures" -eq 0 ]] || exit 1
echo "check-taxbandits-secrets.sh: all tests passed."
