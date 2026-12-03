#!/usr/bin/env bash
# The skill is versioned with the packages: metadata.version must equal build/Version.props.
set -euo pipefail

skill_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
root="$(git -C "$skill_dir" rev-parse --show-toplevel 2>/dev/null || true)"
[[ -n "$root" ]] || root="$(cd "$skill_dir/../../.." && pwd)"

props="$root/build/Version.props"
[[ -f "$props" ]] || { echo "not inside the Keel repository: $props is missing" >&2; exit 2; }

package_version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$props" | head -1)"
skill_version="$(sed -n 's/^  version: \(.*\)$/\1/p' "$skill_dir/SKILL.md" | head -1)"

[[ -n "$package_version" && -n "$skill_version" ]] || { echo "cannot read both versions" >&2; exit 2; }

if [[ "$package_version" != "$skill_version" ]]; then
  echo "version mismatch: build/Version.props $package_version, skill $skill_version" >&2
  exit 1
fi

echo "version: $skill_version (package and skill agree)"
