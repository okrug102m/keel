#!/usr/bin/env bash
# Publishes the packages from artifacts/ to the Forgejo NuGet registry of the repository owner and links them
# to the repository, so they show up in its Packages tab.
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
# A local run does not set the CI variables, and `set -u` fails on an empty reference.
repository="${FORGEJO_REPOSITORY:-${GITHUB_REPOSITORY:-}}"
repository="${repository#*/}"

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

  # A push only fills the owner registry. Linking the package to the repository is what puts it on the
  # repository Packages page, and it survives later versions of the same package.
  name="$(basename "$package" .nupkg | sed -E 's/\.[0-9]+\.[0-9]+\.[0-9]+([-.][0-9A-Za-z.-]+)?$//')"
  link_url="${server%/}/api/v1/packages/$owner/nuget/$name/-/link/$repository"

  if ! command -v curl >/dev/null 2>&1; then
    echo "curl is missing, skipped linking $name to $repository"
    continue
  fi

  status="$(curl -s -o /dev/null -w '%{http_code}' -H "Authorization: token $token" -X POST "$link_url")"

  case "$status" in
    201|204) echo "linked $name to $repository" ;;
    # Forgejo answers 400 for a package that already points at the repository.
    400) echo "$name is already linked to $repository" ;;
    *) echo "could not link $name to $repository (HTTP $status)" >&2 ;;
  esac
done

echo "published ${#packages[@]} package(s) to the $owner registry"
