#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."

scratch=$(mktemp -d)
trap 'rm -rf "$scratch"' EXIT
fixture=tests/Electron2D.Tests/Fixtures/MIDI
project=tests/MIDIInput.Consumer

git rev-parse HEAD
sw_vers
uname -m
dotnet --version
xcrun clang --version

xcrun clang -std=c11 -Wall -Wextra -Werror -fblocks -dynamiclib \
    -framework CoreMIDI -framework CoreFoundation "$fixture/coremidi.c" -o "$scratch/producer.dylib"
xcrun clang -std=c11 -Wall -Wextra -Werror -fblocks -dynamiclib \
    -framework CoreFoundation "$fixture/coremidi-refusal.c" -o "$scratch/refusal.dylib"

dotnet run --project "$project" -c Release -p:Electron2DMIDIHeadless=true -- coremidi "$scratch/producer.dylib"
dotnet run --project "$project" -c Release -p:Electron2DMIDIHeadless=true --no-build -- coremidi-refusal "$scratch/refusal.dylib"
test -z "$(git status --porcelain)"
