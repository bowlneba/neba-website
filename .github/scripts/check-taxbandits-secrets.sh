#!/usr/bin/env bash
# Checks that each TaxBandits secret is set and holds no whitespace. A missing or changed one would
# otherwise show up only when the new api asks for a token, after migrations. Never prints a value.
set -euo pipefail

failures=0

for name in TAXBANDITS_CLIENT_ID TAXBANDITS_CLIENT_SECRET TAXBANDITS_USER_TOKEN TAXBANDITS_REFERENCE_ID; do
  value="${!name:-}"

  if [[ -z "$value" || "$value" =~ [[:space:]] ]]; then
    echo "::error::$name must be set and hold no whitespace." >&2
    failures=$((failures + 1))
  fi
done

[[ "$failures" -eq 0 ]] || exit 1
echo "The TaxBandits secrets are set and hold no whitespace."
