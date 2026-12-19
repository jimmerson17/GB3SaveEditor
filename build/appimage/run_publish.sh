#!/bin/bash
# Runs inside the SDK container: publish off the (slow) host mount onto local fs, copy back.
set -ex
rm -rf /app
mkdir -p /app
cp -r /src/. /app/
cd /app
dotnet publish src/GB3SaveEditor.App -c Release -r linux-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o /app/pub
rm -rf /src/out
mkdir -p /src/out
cp -r /app/pub /src/out/publish
echo PUBLISH_DONE
