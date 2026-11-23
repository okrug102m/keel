#!/usr/bin/env bash
# Publishes the packages from artifacts/ to a NuGet feed.
#
#   NUGET_SOURCE=https://nuget.pkg.github.com/<owner>/index.json \
#   NUGET_TOKEN=<token> ./scripts/publish.sh
#
# Without NUGET_SOURCE or NUGET_TOKEN the script reports why it skipped and exits 0, so a local run
# of the CI script never fails on a missing secret.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
output="$root/artifacts"

source="${NUGET_SOURCE:-}"
token="${NUGET_TOKEN:-}"

if [[ -z "$source" || -z "$token" ]]; then
  echo "NUGET_SOURCE and NUGET_TOKEN are not set, nothing to publish"
  exit 0
fi

shopt -s nullglob
packages=("$output"/*.nupkg)

if [[ ${#packages[@]} -eq 0 ]]; then
  echo "no packages in $output: run scripts/pack.sh first" >&2
  exit 1
fi

# NuGet refuses a plain HTTP source unless the source is marked as insecure; a local registry usually
# runs without TLS. The token never goes into the file: it is passed as the --api-key argument.
config=()
if [[ "$source" == http://* ]]; then
  file="$(mktemp)"
  trap 'rm -f "$file"' EXIT
  cat >"$file" <<CONFIG
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="target" value="$source" allowInsecureConnections="true" />
  </packageSources>
</configuration>
CONFIG
  source="target"
  config=(--configfile "$file")
fi

for package in "${packages[@]}"; do
  echo "publishing $(basename "$package")"
  dotnet nuget push "$package" --source "$source" "${config[@]}" --api-key "$token" --skip-duplicate
done

echo "published ${#packages[@]} package(s)"
