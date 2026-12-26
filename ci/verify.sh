#!/bin/bash
set -euo pipefail
sw_vers
machine=$(uname -m)
echo "Runner CPU $machine"
if [[ "$1" == arm64 ]]; then test "$machine" = arm64; else test "$machine" = x86_64; fi
pkg="$PWD/package/FlyingSword-mac-$1.zip"
out="$PWD/out"
mkdir -p "$out" "$RUNNER_TEMP/unpacked"
shasum -a 256 "$pkg"
unzip -tq "$pkg"
ditto -x -k "$pkg" "$RUNNER_TEMP/unpacked"
app="$RUNNER_TEMP/unpacked/FlyingSword.app"
bin="$app/Contents/MacOS/FlyingSwordTrail"
test -x "$bin"
file "$bin"
test "$(lipo -archs "$bin")" = "$machine"
plutil -lint "$app/Contents/Info.plist"
test "$(plutil -extract CFBundleShortVersionString raw "$app/Contents/Info.plist")" = 1.0.8
test "$(plutil -extract CFBundleVersion raw "$app/Contents/Info.plist")" = 1.0.8
codesign --verify --strict --deep --verbose=2 "$app"
(cd "$app/Contents" && find . -type f | sort | xargs shasum -a 256) > "$out/sha256.txt"
"$bin" --self-test
"$bin" --preview-array "$out/preview.png"
test -s "$out/preview.png"
sips -g pixelWidth -g pixelHeight "$out/preview.png"
swiftc -O -o "$RUNNER_TEMP/drive" ci/drive.swift
"$RUNNER_TEMP/drive" "$app" "$out"
