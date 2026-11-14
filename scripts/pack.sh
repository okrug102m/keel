#!/usr/bin/env bash
# Builds the NuGet packages into artifacts/ and verifies the important entries.
# Usage: ./scripts/pack.sh [Configuration] (default Release)
#
# The two mobile packages need the android and ios workloads; the Android one also needs an SDK with the
# platform the workload targets, named by ANDROID_HOME.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
configuration="${1:-Release}"
output="$root/artifacts"

rm -rf "$output"
mkdir -p "$output"

projects=(
  "src/Keel.Wpf/Keel.Wpf.csproj"
  "src/Keel.Avalonia/Keel.Avalonia.csproj"
  "src/Keel.Avalonia.Android/Keel.Avalonia.Android.csproj"
  "src/Keel.Avalonia.iOS/Keel.Avalonia.iOS.csproj"
)

for project in "${projects[@]}"; do
  echo "packing $project"
  dotnet pack "$root/$project" -c "$configuration" -o "$output"
done

if ! command -v unzip >/dev/null 2>&1; then
  echo "unzip is required to verify the packages" >&2
  exit 1
fi

package_of() {
  local name="$1"
  local file
  file="$(ls "$output/$name".[0-9]*.nupkg 2>/dev/null | head -n 1)"

  if [[ -z "$file" ]]; then
    echo "package $name was not produced" >&2
    exit 1
  fi

  echo "$file"
}

verify() {
  local name="$1"
  shift
  local package
  package="$(package_of "$name")"
  local listing
  listing="$(unzip -Z1 "$package")"

  for entry in "$@"; do
    if ! grep -qx "$entry" <<<"$listing"; then
      echo "missing '$entry' in $(basename "$package")" >&2
      exit 1
    fi
  done

  echo "verified $(basename "$package")"
}

verify_pattern() {
  local name="$1"
  shift
  local package
  package="$(package_of "$name")"
  local listing
  listing="$(unzip -Z1 "$package")"

  for pattern in "$@"; do
    if ! grep -qE "$pattern" <<<"$listing"; then
      echo "missing '$pattern' in $(basename "$package")" >&2
      exit 1
    fi
  done

  echo "verified $(basename "$package")"
}

verify "Keel.Wpf" \
  "lib/net10.0-windows7.0/Keel.dll" \
  "lib/net10.0-windows7.0/Keel.xml" \
  "lib/net10.0-windows7.0/Keel.Wpf.dll" \
  "lib/net10.0-windows7.0/Keel.Wpf.xml" \
  "analyzers/dotnet/cs/Keel.Generators.dll" \
  "analyzers/dotnet/cs/Keel.Wpf.Generators.dll" \
  "README.md" \
  "icon.png"

verify "Keel.Avalonia" \
  "lib/net10.0/Keel.dll" \
  "lib/net10.0/Keel.xml" \
  "lib/net10.0/Keel.Avalonia.dll" \
  "lib/net10.0/Keel.Avalonia.xml" \
  "analyzers/dotnet/cs/Keel.Generators.dll" \
  "analyzers/dotnet/cs/Keel.Avalonia.Generators.dll" \
  "README.md" \
  "icon.png"

# The mobile packages sit in the folder of their platform, and its number follows the installed workload,
# so the entries are matched by shape instead of an exact name.
verify_pattern "Keel.Avalonia.Android" \
  '^lib/net10\.0-android[0-9.]*/Keel\.Avalonia\.Android\.dll$' \
  '^lib/net10\.0-android[0-9.]*/Keel\.Avalonia\.Android\.xml$' \
  '^README\.md$' \
  '^icon\.png$'

verify_pattern "Keel.Avalonia.iOS" \
  '^lib/net10\.0-ios[0-9.]*/Keel\.Avalonia\.iOS\.dll$' \
  '^lib/net10\.0-ios[0-9.]*/Keel\.Avalonia\.iOS\.xml$' \
  '^README\.md$' \
  '^icon\.png$'

echo "packages are in $output"
