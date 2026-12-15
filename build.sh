#!/usr/bin/env bash
# Builds MadluRelic.dll and packages the installable mod folder as a zip.
set -euo pipefail
cd "$(dirname "$0")"
dotnet build src/MadluRelic/MadluRelic.csproj -c Release -nologo -v quiet
rm -rf dist && mkdir -p dist/MadluRelic
cp -r mod/MadluRelic/. dist/MadluRelic/
cp src/MadluRelic/bin/Release/MadluRelic.dll dist/MadluRelic/
(cd dist && zip -qr MadluRelic.zip MadluRelic)
echo "Built dist/MadluRelic.zip:"
unzip -l dist/MadluRelic.zip
