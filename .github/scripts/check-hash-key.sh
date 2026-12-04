#!/usr/bin/env bash
# Checks that the hash key in the named environment variable (default BOWLER_PII_HASH_KEY) is Base64 of at
# least 32 bytes, as the api requires at startup.
# A bad key would otherwise fail only when the new api starts, after any migrations have run.
# Never prints the value.
set -euo pipefail

python3 -I - "${1:-BOWLER_PII_HASH_KEY}" <<'PY'
import base64, binascii, os, sys

name = sys.argv[1]
value = "".join(os.environ.get(name, "").split())

try:
    length = len(base64.b64decode(value, validate=True))
except (binascii.Error, ValueError):
    length = 0

if length < 32:
    print(f"::error::{name} must be Base64 of at least 32 bytes.", file=sys.stderr)
    sys.exit(1)

print(f"{name} is well formed.")
PY
