#!/usr/bin/env bash
# Report-only quality inventory. This is not a CI gate: it prints the places that deserve a reading before a
# release, not a pass/fail verdict.
#
#   bash scripts/quality-report.sh
#   bash scripts/quality-report.sh > artifacts/quality/quality-report.txt
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

sources=()
for folder in src tests; do
  while IFS= read -r -d '' file; do
    sources+=("$file")
  done < <(find "$folder" -type f -name '*.cs' \
    -not -path '*/bin/*' -not -path '*/obj/*' -not -path '*/artifacts/*' -print0 | sort -z)
done

echo "# Keel quality report"
echo
echo "Generated from: $(git rev-parse --short HEAD 2>/dev/null || echo unknown)"
echo "Sources: ${#sources[@]} C# files under src/ and tests/"
echo

echo "## Files over 500 lines"
printf '%s\n' "${sources[@]}" | while IFS= read -r file; do
  lines="$(wc -l < "$file")"
  if (( lines > 500 )); then
    printf '%5d %s\n' "$lines" "$file"
  fi
done | sort -nr

echo
echo "## Methods over 50 lines (heuristic: a declaration and its brace body)"
python3 - "$root" <<'PY'
import re
import sys
from pathlib import Path

root = Path(sys.argv[1])
files = sorted(
    path
    for folder in ("src", "tests")
    for path in (root / folder).rglob("*.cs")
    if not any(part in {"bin", "obj", "artifacts"} for part in path.parts)
)

declaration = re.compile(
    r"^\s*(?:public|protected|private|internal|static|virtual|override|async|sealed|partial|abstract|extern|unsafe|new)\b"
    r"[^;{}]*\([^;{}]*\)\s*(\{|$)"
)
records = []

for path in files:
    text = path.read_text(encoding="utf-8", errors="replace").splitlines()
    depth = 0
    start = None
    start_depth = 0
    signature = ""

    for number, line in enumerate(text, 1):
        stripped = line.strip()

        if start is None and "(" in stripped and not stripped.startswith(("//", "/*", "*")):
            if declaration.search(stripped) and not stripped.endswith(";") \
              and not re.search(r"\b(class|record|struct|interface)\b", stripped):
                start = number
                start_depth = depth
                signature = stripped

        depth += line.count("{") - line.count("}")

        if start is not None and number > start and depth <= start_depth:
            length = number - start + 1
            if length > 50:
                records.append((length, str(path.relative_to(root)), start, signature[:100]))
            start = None
            signature = ""

for length, path, start, signature in sorted(records, reverse=True):
    print(f"{length:5d} lines  {path}:{start}  {signature}")
PY

echo
echo "## Static fields that are not readonly or const"
rg -n --pcre2 --glob '*.cs' --glob '!**/bin/**' --glob '!**/obj/**' \
  '(?<!const\s)(?<!readonly\s)\bstatic\b' src tests \
  | rg -v 'static readonly|static class|static partial|static void|static Task|static ValueTask|static async|static event|static delegate|static [A-Za-z_][A-Za-z0-9_<>,.?\[\]]*\s+[A-Za-z_][A-Za-z0-9_]*\s*\(' \
  || true

echo
echo "## TaskCompletionSource declarations"
rg -n --pcre2 --glob '*.cs' --glob '!**/bin/**' --glob '!**/obj/**' \
  'TaskCompletionSource' src tests || true

echo
echo "## Subscription counts"
printf '+=  %s\n' "$(rg -o --no-filename --glob '*.cs' '\+=' src tests | wc -l)"
printf -- '-=  %s\n' "$(rg -o --no-filename --glob '*.cs' -- '-=' src tests | wc -l)"
