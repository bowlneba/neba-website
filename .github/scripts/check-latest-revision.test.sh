#!/usr/bin/env bash
# Tests check-latest-revision.sh with a fake `az` on the PATH, so no Azure access is needed.
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/check-latest-revision.sh"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

fail() {
  local message="$1"
  echo "FAIL: $message" >&2
  failures=$((failures + 1))
}

mkdir -p "$tmp/bin"

# Fake az: prints the latest and ready revision names, one per line, as `-o tsv` does for a list.
cat > "$tmp/bin/az" <<'FAKE'
#!/usr/bin/env bash
# With FIXTURE_FAIL_ONCE set to a path, the first call creates it and fails.
if [[ -n "${FIXTURE_FAIL_ONCE:-}" && ! -e "$FIXTURE_FAIL_ONCE" ]]; then
  touch "$FIXTURE_FAIL_ONCE"
  exit 1
fi
printf '%s\n%s\n' "$FIXTURE_LATEST" "$FIXTURE_READY"
FAKE
chmod +x "$tmp/bin/az"

run() {
  local latest="$1" ready="$2"
  PATH="$tmp/bin:$PATH" FIXTURE_LATEST="$latest" FIXTURE_READY="$ready" \
    AZURE_RESOURCE_GROUP=rg REVISION_CHECK_ATTEMPTS=2 REVISION_CHECK_DELAY_SECONDS=0 \
    "$script" api web > /dev/null 2>&1
}

run api--2 api--2 || fail "latest is ready: expected success"
! run api--2 api--1 || fail "an older revision is ready: expected failure"
! run api--2 "" || fail "no ready revision: expected failure"
! run "" "" || fail "no revision: expected failure"

FIXTURE_FAIL_ONCE="$tmp/failed-once" run api--2 api--2 || fail "az fails once then recovers: expected success"

[[ "$failures" -eq 0 ]] || exit 1
echo "check-latest-revision.sh: all tests passed."
