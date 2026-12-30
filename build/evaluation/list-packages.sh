#!/usr/bin/env bash
# Writes what the packages in a folder hold: for each its dependencies and the rest of its nuspec, its files, and a hash of every text file. Two
# such folders, from before and after a change, say what the change did to the packages. CONTRIBUTING.md says how to compare them.
#
#   build/evaluation/list-packages.sh <folder with .nupkg files> <new folder>
set -euo pipefail
# sed of macOS stops at a byte that is no UTF-8, in an icon for example.
export LC_ALL=C
if [[ $# != 2 || ! -d "$1" ]]; then echo "Usage: $0 <folder with .nupkg files> <new folder>" >&2; exit 1; fi
packages="$1" output="$2" count=0
mkdir -p "$output"
if [[ -n "$(ls -A "$output")" ]]; then echo "$output is not empty." >&2; exit 1; fi
for package in "$packages"/*.nupkg; do
    [[ -f "$package" ]] || { echo "No packages in $packages." >&2; exit 1; }
    nuspec="$(unzip -Z1 "$package" '*.nuspec' | head -1)"
    # The version of LaunchPad and the commit are those of the build.
    version="$(unzip -p "$package" "$nuspec" | sed -nE 's|.*<version>(.*)</version>.*|\1|p' | head -1)"
    {
        unzip -p "$package" "$nuspec" | sed -E -e "s|\"\[?${version//./\\.}[],)]*\"|\"{version}\"|g" -e "s|>${version//./\\.}<|>{version}<|" -e 's| commit="[^"]*"||' -e 's| branch="[^"]*"||'
        echo
        # NuGet names this file at random.
        unzip -Z1 "$package" | grep -v '^package/services/metadata/core-properties/' | sort | while IFS= read -r file; do
            case "$file" in
                # A build of the same source writes other bytes into these.
                *.dll | *.pdb | *.xml | *.nuspec | *.p7s | *.AssemblyInfo.json | _rels/* | _manifest/*) echo "$file" ;;
                *)
                    hash="$(unzip -p "$package" "${file//[/\\[}" | sed "s|${version//./\\.}|{version}|g" | shasum -a 256 | cut -c1-16)"
                    echo "$file $hash"
                    ;;
            esac
        done
    } > "$output/$(basename "$package" ".$version.nupkg").txt"
    count=$((count + 1))
done
echo "$count packages -> $output"
