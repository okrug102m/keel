#!/usr/bin/env bash
# Builds the two mobile picture-in-picture assemblies. They are deliberately not part of Keel.sln: a build
# of the desktop packages must not need the mobile workloads. Android also needs an Android SDK with the
# target platform installed; pass -p:AndroidSdkDirectory=... when the SDK is not on ANDROID_HOME.
set -euo pipefail

cd "$(dirname "$0")/.."

dotnet build src/Keel.Avalonia.Android/Keel.Avalonia.Android.csproj -c Release "$@"
dotnet build src/Keel.Avalonia.iOS/Keel.Avalonia.iOS.csproj -c Release "$@"
