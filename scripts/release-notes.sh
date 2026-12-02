#!/usr/bin/env bash
# Prints the CHANGELOG.md section "## [<version>]" (without its heading).
# Usage: scripts/release-notes.sh <version> [CHANGELOG.md]
# Exits 1 when the section is missing or empty, so a release tag can't ship
# without notes.
set -euo pipefail
version="${1:?usage: release-notes.sh <version> [changelog]}"
changelog="${2:-CHANGELOG.md}"
notes="$(awk -v heading="## [$version]" '
  index($0, heading) == 1 { found = 1; next }
  found && /^## \[/       { exit }
  found                   { print }
' "$changelog")"
if [[ -z "${notes//[[:space:]]/}" ]]; then
  echo "error: $changelog has no non-empty '## [$version]' section" >&2
  exit 1
fi
printf '%s\n' "$notes"
