#!/usr/bin/env bash
# Builds the framework-dependent Linux release: bash packaging/publish.sh [outdir]
# The default outdir is <repo>/dist/suit-shoot. Works from any current directory.
set -euo pipefail

repo=$(cd "$(dirname "$(readlink -f "${BASH_SOURCE[0]}")")/.." && pwd)
out=${1:-$repo/dist/suit-shoot}
mkdir -p "$out"
out=$(cd "$out" && pwd)

if [ "$out" = "/" ] || [ "$out" = "${HOME:-}" ]; then echo "refusing to empty $out" >&2; exit 2; fi
# Only empty a folder that is already empty or that an earlier run of this script published (marked by .suitshoot-release).
if [ ! -e "$out/.suitshoot-release" ] && [ -n "$(find "$out" -mindepth 1 -maxdepth 1 -print -quit)" ]; then
    echo "refusing to empty $out: not a suit-shoot release folder" >&2
    exit 2
fi
find "$out" -mindepth 1 -maxdepth 1 -exec rm -rf {} +

# No RID on purpose (NU1101 on Fedora's SDK); the user installs the .NET 10 runtime.
dotnet publish "$repo/src/SuitShoot/SuitShoot.csproj" -c Release -o "$out" -p:NuGetAudit=false --disable-build-servers

# The host only probes the current RID's native folder, so keep the Linux ones only.
if [ -d "$out/runtimes" ]; then
    for rt in "$out"/runtimes/*/; do
        [ -d "$rt" ] || continue
        rt=${rt%/}
        case "${rt##*/}" in
            linux-*) ;;
            *) rm -rf "$rt" ;;
        esac
    done
fi

chmod +x "$out/suit-shoot" "$out/install-desktop.sh"
: > "$out/.suitshoot-release"
echo "published $out"
