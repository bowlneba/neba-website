#!/usr/bin/env bash
# Checks the TaxBandits secrets before a deploy. A missing or changed one would otherwise show up only when the
# new api asks for a token, or when staff prepare 1099s. Never prints a value.
set -euo pipefail

failures=0

fail() {
  local message="$1"
  echo "::error::$message" >&2
  failures=$((failures + 1))
}

for name in TAXBANDITS_CLIENT_ID TAXBANDITS_CLIENT_SECRET TAXBANDITS_USER_TOKEN TAXBANDITS_REFERENCE_ID \
  TAXBANDITS_PAYER_BUSINESS_ID TAXBANDITS_PAYER_CONTACT_PHONE TAXBANDITS_PAYER_CONTACT_EMAIL; do
  value="${!name:-}"

  if [[ -z "$value" || "$value" =~ [[:space:]] ]]; then
    fail "$name must be set and hold no whitespace."
  fi
done

# Names may hold spaces inside.
for name in TAXBANDITS_PAYER_CONTACT_FIRST_NAME TAXBANDITS_PAYER_CONTACT_LAST_NAME; do
  value="${!name:-}"

  if [[ -z "$value" || "$value" =~ ^[[:space:]] || "$value" =~ [[:space:]]$ || "$value" =~ [[:cntrl:]] ]]; then
    fail "$name must be set, with no line breaks and no spaces at either end."
  fi
done

# Optional: blank leaves TIN tokenization off.
if [[ "${TAXBANDITS_TIN_PUBLIC_KEY:-}" =~ [[:space:]] ]]; then
  fail "TAXBANDITS_TIN_PUBLIC_KEY must hold no whitespace: use the key's base64 body on one line."
fi

[[ "$failures" -eq 0 ]] || exit 1
echo "The TaxBandits secrets are set and well formed."
