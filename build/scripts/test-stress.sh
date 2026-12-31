#!/usr/bin/env bash
# The tests that repeat a race, with all their rounds. In a normal run they do a few (GrpcModelConcurrencyTests).
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."

export LAUNCHPAD_STRESS_ROUNDS="${LAUNCHPAD_STRESS_ROUNDS:-50}"
project="$(git ls-files ':(glob)**/Api.Functional.Tests.csproj')"
if [ ! -f "$project" ]; then
    echo "No project Api.Functional.Tests, or more than one." >&2
    exit 1
fi

framework="$(dotnet msbuild "$project" -getProperty:LaunchPadLatestTargetFramework)"
# Release, as in the build. A filter that finds nothing, as after a rename, fails.
dotnet run --project "$project" --configuration Release --framework "$framework" -- --treenode-filter '/*/*/GrpcModelConcurrencyTests/*' --minimum-expected-tests 2
