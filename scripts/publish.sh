#!/usr/bin/env bash
# Publishes the packages from artifacts/ to the Forgejo NuGet registry of the repository owner.
# Usage: FORGEJO_URL=http://host:3000 NUGET_TOKEN=<token> ./scripts/publish.sh [owner]
#
# The token needs the write:package scope. Without FORGEJO_URL or NUGET_TOKEN the script reports why it
# skipped and exits 0, so a local run of the CI script never fails on a missing secret.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
output="$root/artifacts"

server="${FORGEJO_URL:-}"
token="${NUGET_TOKEN:-}"
owner="${1:-${GITHUB_REPOSITORY_OWNER:-${FORGEJO_REPOSITORY_OWNER:-}}}"

if [[ -z "$server" || -z "$token" ]]; then
  echo "FORGEJO_URL and NUGET_TOKEN are not set, nothing to publish"
  exit 0
fi

if [[ -z "$owner" ]]; then
  echo "the registry owner is unknown: pass it as the first argument or set GITHUB_REPOSITORY_OWNER" >&2
  exit 1
fi

shopt -s nullglob
packages=("$output"/*.nupkg)

if [[ ${#packages[@]} -eq 0 ]]; then
  echo "no packages in $output: run scripts/pack.sh first" >&2
  exit 1
fi

source_url="${server%/}/api/packages/$owner/nuget/index.json"

# NuGet refuses a plain HTTP source unless it is listed with allowInsecureConnections, and a local Forgejo
# usually runs without TLS. The token never goes into this file: it is passed as the --api-key argument.
config="$(mktemp)"
trap 'rm -f "$config"' EXIT

cat >"$config" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="forgejo" value="$source_url" allowInsecureConnections="true" />
  </packageSources>
</configuration>
EOF

for package in "${packages[@]}"; do
  echo "publishing $(basename "$package") to $source_url"
  dotnet nuget push "$package" --source forgejo --configfile "$config" --api-key "$token" --skip-duplicate
done

echo "published ${#packages[@]} package(s) to the $owner registry"
