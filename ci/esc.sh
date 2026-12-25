#!/bin/bash
# Pass: with the sword app in front, v1.0.7 clears the screen by the first screenshot after every Esc press.
# The released v1.0.6 runs in turn on the same machine; it must still stall, or the run proves nothing.
set -uo pipefail
swiftc -O -o "$RUNNER_TEMP/esc" ci/esc.swift || exit 1
for v in 106 107; do mkdir -p "$RUNNER_TEMP/$v" && ditto -x -k p$v/FlyingSword-mac-x64.zip "$RUNNER_TEMP/$v" || exit 1; shasum -a 256 p$v/FlyingSword-mac-x64.zip; done
for k in $(seq 1 8); do
  for v in 106 107; do
    mkdir -p "out/$v-$k"
    "$RUNNER_TEMP/esc" "$RUNNER_TEMP/$v/FlyingSword.app" "$PWD/out/$v-$k" | grep -E '^TRIAL' | sed "s/^/v$v k$k /"
    pkill -x FlyingSwordTrail; sleep 2
  done
done
