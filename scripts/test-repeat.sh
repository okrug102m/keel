#!/usr/bin/env bash
# Repeats the full solution test run and records every log under artifacts/test-repeat.
set -u

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
count="${1:-10}"
solution="${2:-Keel.sln}"
out="$root/artifacts/test-repeat"
mkdir -p "$out"

passed=0
failed=0
started=$(date +%s)

for run in $(seq 1 "$count"); do
  log="$out/run-$run.log"
  printf 'run %d/%d ... ' "$run" "$count"

  if (cd "$root" && dotnet test "$solution" -c Release --logger "console;verbosity=minimal") >"$log" 2>&1; then
    passed=$((passed + 1))
    printf 'passed'
  else
    failed=$((failed + 1))
    printf 'FAILED'
  fi

  grep -E 'Passed!|Failed!|error [A-Z]+[0-9]+' "$log" | tail -1 || true
done

elapsed=$(( $(date +%s) - started ))
printf '\n%d run(s): %d passed, %d failed, %d s\n' "$count" "$passed" "$failed" "$elapsed"
printf 'logs: %s\n' "$out"

test "$failed" -eq 0
