#!/usr/bin/env bash
# Builds the NuGet packages into artifacts/ and verifies the important entries.
# Usage: ./scripts/pack.sh [Configuration] [--all|--desktop-only|--no-mobile|--android|--ios]
#
# The mobile packages need the android and ios workloads; the Android one also needs an SDK with the
# platform the workload targets, named by ANDROID_HOME. The web package packs without wasm-tools; only a
# native/AOT publish needs it. CI builds each group on a runner that has the required workload, so a machine
# without them packs a subset.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
usage="usage: $0 [Configuration] [--all|--desktop-only|--no-mobile|--android|--ios]"
configuration="Release"
target="all"

for argument in "$@"; do
  case "$argument" in
    --all) target="all" ;;
    --desktop-only) target="desktop" ;;
    --no-mobile) target="desktop-web" ;;
    --android) target="android" ;;
    --ios) target="ios" ;;
    -*) echo "$usage" >&2; exit 2 ;;
    *) configuration="$argument" ;;
  esac
done

pack_desktop=0
pack_web=0
pack_android=0
pack_ios=0

case "$target" in
  all) pack_desktop=1; pack_web=1; pack_android=1; pack_ios=1 ;;
  desktop) pack_desktop=1 ;;
  desktop-web) pack_desktop=1; pack_web=1 ;;
  android) pack_android=1 ;;
  ios) pack_ios=1 ;;
esac

if ! command -v dotnet >/dev/null 2>&1; then
  echo "dotnet is required" >&2
  exit 1
fi

if ! command -v unzip >/dev/null 2>&1; then
  echo "unzip is required to verify the packages" >&2
  exit 1
fi

if (( pack_android )) && ! dotnet workload list 2>/dev/null | grep -qi android; then
  echo "the android workload is required for --android" >&2
  exit 1
fi

if (( pack_ios )) && ! dotnet workload list 2>/dev/null | grep -qi ios; then
  echo "the ios workload is required for --ios" >&2
  exit 1
fi

output="$root/artifacts"

rm -rf "$output"
mkdir -p "$output"

projects=()

if (( pack_desktop )); then
  projects+=("src/Keel.Avalonia/Keel.Avalonia.csproj")
fi

if (( pack_web )); then
  projects+=("src/Keel.Avalonia.Web/Keel.Avalonia.Web.csproj")
fi

if (( pack_android )); then
  projects+=(
    "src/Keel.Avalonia.Android/Keel.Avalonia.Android.csproj"
    "src/Keel.Notifications.Android/Keel.Notifications.Android.csproj"
  )
fi

if (( pack_ios )); then
  projects+=("src/Keel.Avalonia.iOS/Keel.Avalonia.iOS.csproj")
fi

for project in "${projects[@]}"; do
  echo "packing $project"
  dotnet pack "$root/$project" -c "$configuration" -o "$output"
done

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

if (( pack_desktop )); then
  verify "Keel.Avalonia" \
    "lib/net10.0/Keel.dll" \
    "lib/net10.0/Keel.xml" \
    "lib/net10.0/ru/Keel.resources.dll" \
    "lib/net10.0/Keel.Avalonia.dll" \
    "lib/net10.0/Keel.Avalonia.xml" \
    "analyzers/dotnet/cs/Keel.Generators.dll" \
    "analyzers/dotnet/cs/Keel.Avalonia.Generators.dll" \
    "README.md" \
    "icon.png"
fi

if (( pack_android )); then
  # The mobile packages sit in the folder of their platform, and its number follows the installed workload,
  # so the entries are matched by shape instead of an exact name.
  verify_pattern "Keel.Avalonia.Android" \
    '^lib/net10\.0-android[0-9.]*/Keel\.Avalonia\.Android\.dll$' \
    '^lib/net10\.0-android[0-9.]*/Keel\.Avalonia\.Android\.xml$' \
    '^README\.md$' \
    '^icon\.png$'

  verify_pattern "Keel.Notifications.Android" \
    '^lib/net10\.0-android[0-9.]*/Keel\.Notifications\.Android\.dll$' \
    '^lib/net10\.0-android[0-9.]*/Keel\.Notifications\.Android\.xml$' \
    '^README\.md$' \
    '^icon\.png$'
fi

if (( pack_ios )); then
  verify_pattern "Keel.Avalonia.iOS" \
    '^lib/net10\.0-ios[0-9.]*/Keel\.Avalonia\.iOS\.dll$' \
    '^lib/net10\.0-ios[0-9.]*/Keel\.Avalonia\.iOS\.xml$' \
    '^README\.md$' \
    '^icon\.png$'
fi

if (( pack_web )); then
  verify_pattern "Keel.Avalonia.Web" \
    '^lib/net10\.0-browser[0-9.]*/Keel\.Avalonia\.Web\.dll$' \
    '^lib/net10\.0-browser[0-9.]*/Keel\.Avalonia\.Web\.xml$' \
    '^README\.md$' \
    '^icon\.png$'
fi

echo "packages are in $output"
