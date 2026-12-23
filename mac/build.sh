#!/bin/bash
# Builds FlyingSword.app for macOS 12 or later. Runs on macOS and Linux. Needs the .NET 10 SDK and zip.
#   ./build.sh            both Apple silicon and Intel
#   ./build.sh arm64      one of them (arm64 or x64)
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
root=$(dirname "$here")
dist="$here/dist"

for arch in ${1:-arm64 x64}; do
  out="$dist/$arch"
  app="$out/FlyingSword.app/Contents"
  rm -rf "$out"
  mkdir -p "$app/MacOS" "$app/Resources"

  dotnet publish "$here/FlyingSwordTrail.Mac.csproj" -c Release -r "osx-$arch" --self-contained \
    -p:PublishSingleFile=true --artifacts-path "$here/obj/$arch" -o "$app/MacOS" --nologo -v quiet

  cp "$here/Info.plist" "$app/"
  cp "$here/AppIcon.icns" "$app/Resources/"
  cp -R "$root/effects" "$app/Resources/"
  for style in "$root"/cursors/*/; do
    to="$app/Resources/cursors/$(basename "$style")"
    mkdir -p "$to"
    cp "$style"{normal.ani,cursor_160.png,array_swords.png} "$to/"
  done

  # Ad hoc signature. Without one for the whole bundle, macOS calls a downloaded app damaged.
  if command -v codesign >/dev/null; then
    codesign --force --deep --sign - "$out/FlyingSword.app"
  elif command -v rcodesign >/dev/null; then
    rcodesign sign "$out/FlyingSword.app"
  else
    echo "warning: no codesign or rcodesign, the bundle is not signed" >&2
  fi

  (cd "$out" && rm -f "../FlyingSword-mac-$arch.zip" && zip -qry "../FlyingSword-mac-$arch.zip" FlyingSword.app)
  echo "Built $dist/FlyingSword-mac-$arch.zip"
done
