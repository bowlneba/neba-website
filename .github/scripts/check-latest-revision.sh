#!/usr/bin/env bash
# Waits until the latest revision of each named Container App is the ready one. In single-revision
# mode the old revision keeps answering /health while a new one fails to start, so a smoke test
# alone cannot show that the deployed code is serving. Reads Azure only.
#
# Usage: check-latest-revision.sh <app>...   (needs AZURE_RESOURCE_GROUP and a signed-in az)
set -euo pipefail

: "${AZURE_RESOURCE_GROUP:?AZURE_RESOURCE_GROUP is not set}"
[[ $# -gt 0 ]] || { echo "::error::Name at least one container app." >&2; exit 1; }

attempts="${REVISION_CHECK_ATTEMPTS:-30}"
delay="${REVISION_CHECK_DELAY_SECONDS:-10}"

check() {
  local app="$1" attempt revisions latest ready
  for attempt in $(seq 1 "$attempts"); do
    # A failed call (throttling, a 5xx) is another attempt, not the end of the script.
    if ! revisions="$(az resource show \
      --resource-group "$AZURE_RESOURCE_GROUP" \
      --resource-type Microsoft.App/containerApps \
      --name "$app" \
      --query "[properties.latestRevisionName, properties.latestReadyRevisionName]" \
      --output tsv | tr '\n' ' ')"; then
      revisions=""
    fi
    read -r latest ready <<< "$revisions" || true

    if [[ -n "${latest:-}" && "$latest" == "${ready:-}" ]]; then
      echo "OK: $app is serving revision $latest"
      return 0
    fi

    echo "Waiting for $app: latest ${latest:-unknown}, ready ${ready:-unknown} (attempt $attempt)..."
    sleep "$delay"
  done

  echo "::error::The latest revision of $app is not ready." >&2
  return 1
}

for app in "$@"; do
  check "$app"
done
