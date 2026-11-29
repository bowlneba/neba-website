#!/usr/bin/env bash
# Checks that LEGACY_SSN_PASSPHRASE holds no whitespace. It was generated and piped straight into the
# secret, so a space or line break means it was changed on the way, and no legacy SSN would decrypt.
# Never prints the value.
set -euo pipefail

value="${LEGACY_SSN_PASSPHRASE:-}"

if [[ -z "$value" || "$value" =~ [[:space:]] ]]; then
  echo "::error::LEGACY_SSN_PASSPHRASE must be set and hold no whitespace." >&2
  exit 1
fi

echo "The legacy SSN passphrase holds no whitespace."
