#!/usr/bin/env bash
# The version of all packages lives in build/Version.props, and the agent skill in .agents/skills/keel mirrors it:
# the script edits and commits both.
#
#   scripts/bump.sh patch|minor|major   raise one part of the version
#   scripts/bump.sh 1.4.0               set the version explicitly
#   scripts/bump.sh patch --push        also push (the tag is made by the same commit)
set -euo pipefail

cd "$(dirname "$0")/.."

file="build/Version.props"
usage="usage: scripts/bump.sh patch|minor|major|<X.Y.Z> [--push]"

[[ $# -ge 1 ]] || { echo "$usage" >&2; exit 2; }

current=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$file" | head -1)
[[ -n "$current" ]] || { echo "no <Version> in $file" >&2; exit 1; }

IFS=. read -r major minor patch <<< "$current"

case "$1" in
  major) next="$((major + 1)).0.0" ;;
  minor) next="${major}.$((minor + 1)).0" ;;
  patch) next="${major}.${minor}.$((patch + 1))" ;;
  *.*.*) next="$1" ;;
  *) echo "$usage" >&2; exit 2 ;;
esac

[[ "$next" != "$current" ]] || { echo "version is already $current" >&2; exit 1; }

count=$(grep -c "<Version>${current}</Version>" "$file" || true)
[[ "$count" -eq 1 ]] || { echo "expected one <Version>${current}</Version> in $file, found $count" >&2; exit 1; }

sed -i "s:<Version>${current}</Version>:<Version>${next}</Version>:" "$file"
grep -q "<Version>${next}</Version>" "$file" || { echo "failed to set version in $file" >&2; exit 1; }

skill=".agents/skills/keel/SKILL.md"

echo "$current -> $next"
git add "$file"

if [[ -f "$skill" ]]; then
  skill_count=$(grep -c "^  version: ${current}$" "$skill" || true)
  [[ "$skill_count" -eq 1 ]] || { echo "expected one version line in $skill, found $skill_count" >&2; exit 1; }

  sed -i "s/^  version: .*/  version: ${next}/" "$skill"
  git add "$skill"
fi
git commit -q -m "Release ${next}"
git tag -a "v${next}" -m "Keel ${next}"

if [[ "${2:-}" == "--push" ]]; then
  git push origin HEAD --follow-tags
  echo "pushed v${next}"
else
  echo "commit and tag v${next} are local, add --push to publish them"
fi
