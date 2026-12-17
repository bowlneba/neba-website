#!/usr/bin/env bash
# Tests check-taxbandits-secrets.sh with made-up values.
set -euo pipefail

script="$(dirname "${BASH_SOURCE[0]}")/check-taxbandits-secrets.sh"
unspaced=(TAXBANDITS_CLIENT_ID TAXBANDITS_CLIENT_SECRET TAXBANDITS_USER_TOKEN TAXBANDITS_REFERENCE_ID
  TAXBANDITS_PAYER_BUSINESS_ID TAXBANDITS_PAYER_CONTACT_PHONE TAXBANDITS_PAYER_CONTACT_EMAIL)
spaced=(TAXBANDITS_PAYER_CONTACT_FIRST_NAME TAXBANDITS_PAYER_CONTACT_LAST_NAME)
optional=TAXBANDITS_TIN_PUBLIC_KEY
failures=0

# Real keys: the script reads the key's size.
public_key() {
  local bits="$1"
  openssl genpkey -algorithm RSA -pkeyopt "rsa_keygen_bits:$bits" 2>/dev/null \
    | openssl pkey -pubout -outform DER 2>/dev/null | openssl base64 -A
}
key="$(public_key 2048)"
short_key="$(public_key 1024)"

fail() {
  local message="$1"
  echo "FAIL: $message" >&2
  failures=$((failures + 1))
}

# Runs the script with every secret set to "made-up", except the one named, which gets the value given.
run_with() {
  local changed="$1" value="$2" name
  local settings=()

  for name in "${unspaced[@]}" "${spaced[@]}" "$optional"; do
    if [[ "$name" == "$changed" ]]; then
      settings+=("$name=$value")
    else
      if [[ "$name" == "$optional" ]]; then
        settings+=("$name=$key")
      else
        settings+=("$name=made-up")
      fi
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
run_with "$optional" "" > /dev/null || fail "no public key: expected success"
expect_failure "inner space" "$optional" "secret value"
expect_failure "not a key" "$optional" "secret"
expect_failure "truncated" "$optional" "${key:0:100}"
expect_failure "too short a key" "$optional" "$short_key"

for name in "${unspaced[@]}"; do
  expect_failure "empty" "$name" ""
  expect_failure "inner space" "$name" "secret value"
  expect_failure "trailing newline" "$name" $'secret\n'
done

for name in "${spaced[@]}"; do
  run_with "$name" "two words" > /dev/null || fail "$name inner space: expected success"
  expect_failure "empty" "$name" ""
  expect_failure "leading space" "$name" " secret"
  expect_failure "trailing newline" "$name" $'secret\n'
done

[[ "$failures" -eq 0 ]] || exit 1
echo "check-taxbandits-secrets.sh: all tests passed."
