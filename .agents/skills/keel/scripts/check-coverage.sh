#!/usr/bin/env sh
# Verifies that every "## " section of the Keel README has an entry in references/coverage.md.
# Usage: check-coverage.sh [keel-repo-dir]
# Exit code 1 when a section is not covered.

set -u

repo=${1:-.}
readme="$repo/README.md"
here=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
coverage="$here/../references/coverage.md"

if [ ! -f "$readme" ]; then
  printf 'README not found: %s\n' "$readme" >&2
  exit 2
fi
if [ ! -f "$coverage" ]; then
  printf 'coverage ledger not found: %s\n' "$coverage" >&2
  exit 2
fi

headings=$(mktemp)
missing=$(mktemp)
trap 'rm -f "$headings" "$missing"' EXIT INT TERM

grep '^## ' "$readme" | sed 's/^## //' > "$headings"

total=0
while IFS= read -r heading; do
  total=$((total + 1))
  slug=$(printf '%s' "$heading" \
    | tr '[:upper:]' '[:lower:]' \
    | sed -e 's/`//g' \
          -e 's/[^a-z0-9 -]//g' \
          -e 's/  */ /g' \
          -e 's/ /-/g' \
          -e 's/^-//' \
          -e 's/-$//')
  if ! grep -q -- "#$slug" "$coverage"; then
    printf '%s (#%s)\n' "$heading" "$slug" >> "$missing"
  fi
done < "$headings"

if [ -s "$missing" ]; then
  printf 'MISSING sections:\n'
  sed 's/^/  /' "$missing"
  printf 'coverage: %s of %s sections are mapped\n' "$((total - $(wc -l < "$missing")))" "$total"
  exit 1
fi

printf 'coverage: all %s README sections are mapped\n' "$total"
