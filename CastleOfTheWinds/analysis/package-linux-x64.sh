#!/bin/sh
# Build and check a local archive using the supplied game files.
set -eu
cd "$(dirname "$0")/.."
output=${1:?Pass a new output directory}
mkdir "$output"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
name=CastleOfTheWinds-linux-x64
dotnet publish -c Release -p:GameDistribution=true -r linux-x64 --self-contained true -o "$work/$name"
cp PLAY.txt "$work/$name/"
tar -C "$work" -czf "$work/$name.tar.gz" "$name"
mkdir "$work/extracted"
tar -C "$work/extracted" -xzf "$work/$name.tar.gz"
analysis/venv/bin/python analysis/check_linux_release.py "$work/extracted/$name"
mv "$work/$name.tar.gz" "$output/"
cd "$output"
sha256sum "$name.tar.gz" > SHA256SUMS
cat SHA256SUMS
