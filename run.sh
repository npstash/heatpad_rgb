#!/usr/bin/env bash
# Launcher. Makes or updates the .NET SDK in .local_assets/dotnet/.
#   run.sh test [dotnet test args]   run the tests
#   run.sh build                     publish the Windows app into .local_assets/publish/
set -euo pipefail
dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
assets="$dir/.local_assets"
dotnet="$assets/dotnet/dotnet"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_CLI_HOME="$assets/dotnet-home"
export NUGET_PACKAGES="$assets/nuget"

sdk_version="$(sed -n 's/.*"version": *"\([^"]*\)".*/\1/p' "$dir/global.json")"
if ! "$dotnet" --list-sdks 2>/dev/null | grep -q "^$sdk_version "; then
    mkdir -p "$assets"
    curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$assets/dotnet-install.sh"
    bash "$assets/dotnet-install.sh" --version "$sdk_version" --install-dir "$assets/dotnet" --no-path
fi

case "${1:-}" in
    test)
        shift
        exec "$dotnet" test "$dir/tests/HeatPad.Core.Tests/HeatPad.Core.Tests.csproj" \
            --results-directory "$assets/test-results" "$@"
        ;;
    build)
        rm -rf "$assets/publish"
        exec "$dotnet" publish "$dir/src/HeatPad/HeatPad.csproj" -c Release -o "$assets/publish"
        ;;
    *)
        echo "usage: run.sh test|build" >&2
        exit 2
        ;;
esac
