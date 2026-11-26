#!/usr/bin/env bash
# Measures a clean and an incremental Release build of the solution: minutes of a reviewer's day are made of
# these two numbers, and only the second one shows whether the build still reuses what it computed last time.
#
# A clean build deletes every bin/ and obj/ of src, tests and samples; an incremental one touches a single
# source file and builds again. Each run is timed separately, min/median/max are printed, and the script fails
# when the incremental median does not beat the clean one by MIN_SPEEDUP percent, so a lost cache is a red
# check and not a comment. The builds are real: they delete the outputs of this working copy, so run the script
# when nothing else is building the tree.
#
# Usage: ./scripts/build-benchmark.sh [runs] [label] [solution]
#   runs      how many clean and incremental builds to time (default 10)
#   label     directory name under artifacts/build-benchmark (default: the current date and time)
#   solution  the solution to build (default Keel.sln)
#
# BUILD_ARGS adds arguments to both builds. MIN_SPEEDUP is the percentage by which the incremental median has
# to beat the clean one (default 25). The negative control from docs/adr/0002 runs the same script with
# BUILD_ARGS=--no-incremental: the second build then redoes everything, the ratio drops to 1.0 and the check
# fails.
#
# Linux only: the timing relies on `date +%s%N` of GNU coreutils. Logs and the table of runs are written to
# artifacts/build-benchmark/<label>/; the folder is ignored by git.
set -u

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
runs="${1:-10}"
label="${2:-$(date +%Y%m%d-%H%M%S)}"
solution="${3:-Keel.sln}"
touched="$root/src/Keel/Services/Composition/ViewLocator.cs"

out="$root/artifacts/build-benchmark/$label"
mkdir -p "$out"

read -r -a build_args <<<"${BUILD_ARGS:-}"
min_speedup="${MIN_SPEEDUP:-25}"

now_ms() { date +%s%N; }

remove_outputs() {
  find "$root/src" "$root/tests" "$root/samples" -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
}

# Times one command, keeps its output in the log of the run and prints the elapsed milliseconds.
measure() {
  local name="$1"
  shift
  local start end

  start=$(now_ms)
  if ! "$@" >"$out/$name.log" 2>&1; then
    echo "$name failed, the log is $out/$name.log" >&2
    return 1
  fi

  end=$(now_ms)
  echo $(( (end - start) / 1000000 ))
}

# Reads the runs table and prints "<min> <median> <max> <spread %>" for the column of the given name.
summary() {
  local column="$1"

  tail -n +2 "$out/runs.tsv" | cut -f"$column" | sort -n | awk '
    { value[NR] = $1 }
    END {
      count = NR
      min = value[1]
      max = value[count]
      median = count % 2 ? value[(count + 1) / 2] : int((value[count / 2] + value[count / 2 + 1]) / 2)
      printf "%d %d %d %.1f\n", min, median, max, (max - min) * 100 / median
    }'
}

{
  echo "date:      $(date -Is)"
  echo "label:     $label"
  echo "solution:  $solution"
  echo "runs:      $runs"
  echo "touched:   ${touched#"$root"/}"
  echo "kernel:    $(uname -srm)"
  echo "cpu:       $(nproc) x $(grep -m1 'model name' /proc/cpuinfo | cut -d: -f2- | sed 's/^ *//')"
  echo "memory:    $(awk '/MemTotal/ { printf "%.1f GiB", $2 / 1048576 }' /proc/meminfo)"
  echo "dotnet:    $(dotnet --version)"
  echo "commit:    $(git -C "$root" rev-parse HEAD)"
  echo "dirty:     $(git -C "$root" status --porcelain | wc -l) changed path(s)"
  echo "clean:     find src tests samples -type d \\( -name bin -o -name obj \\) -prune -exec rm -rf {} +"
  echo "build:     dotnet build $solution -c Release ${BUILD_ARGS:-}"
  echo "threshold: incremental median at least $min_speedup% below the clean one"
  echo "increment: touch ${touched#"$root"/}"
  echo
} | tee "$out/report.txt"

printf 'run\tclean_ms\tincremental_ms\tload1\n' >"$out/runs.tsv"

for run in $(seq 1 "$runs"); do
  remove_outputs
  clean=$(measure "clean-$run" dotnet build "$root/$solution" -c Release "${build_args[@]}") || exit 1

  touch "$touched"
  incremental=$(measure "incremental-$run" dotnet build "$root/$solution" -c Release "${build_args[@]}") || exit 1

  printf '%d\t%d\t%d\t%s\n' "$run" "$clean" "$incremental" "$(cut -d' ' -f1 /proc/loadavg)" >>"$out/runs.tsv"
  printf 'run %2d/%-2d clean %6d ms   incremental %6d ms   load %s\n' \
    "$run" "$runs" "$clean" "$incremental" "$(cut -d' ' -f1 /proc/loadavg)"
done

read -r clean_min clean_median clean_max clean_spread <<<"$(summary 2)"
read -r incremental_min incremental_median incremental_max incremental_spread <<<"$(summary 3)"

{
  echo
  printf '%-12s %8s %8s %8s %8s\n' 'build' 'min, ms' 'median' 'max, ms' 'spread'
  printf '%-12s %8d %8d %8d %7s%%\n' \
    'clean' "$clean_min" "$clean_median" "$clean_max" "$clean_spread"
  printf '%-12s %8d %8d %8d %7s%%\n' \
    'incremental' "$incremental_min" "$incremental_median" "$incremental_max" "$incremental_spread"
  echo
} | tee -a "$out/report.txt"

awk -v clean="$clean_median" -v incremental="$incremental_median" -v threshold="$min_speedup" '
  BEGIN {
    gain = (clean - incremental) * 100 / clean
    printf "incremental is %.1fx faster than clean (median), %.1f%% against a required %d%%\n", \
      clean / incremental, gain, threshold
    exit gain < threshold
  }' | tee -a "$out/report.txt"

if [[ ${PIPESTATUS[0]} -ne 0 ]]; then
  {
    echo "FAILED: the build no longer reuses the outputs of the previous run."
  } | tee -a "$out/report.txt" >&2
  exit 1
fi

echo "runs: $out/runs.tsv" | tee -a "$out/report.txt"
