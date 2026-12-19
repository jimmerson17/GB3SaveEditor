@echo off
set D=C:\Program Files\Docker\Docker\resources\bin\docker.exe
cd /d C:\Users\plex\gb3port
del build.log build.done 2>nul
if exist C:\Users\plex\gb3port\out\publish\gb3saveeditor (echo PUBLISH_CACHED >> build.log) else (
"%D%" run --rm -v C:\Users\plex\gb3port:/src -w /src -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 mcr.microsoft.com/dotnet/sdk:10.0 bash -c "tr -d '\r' < /src/build/appimage/run_publish.sh > /tmp/rp.sh && bash /tmp/rp.sh" >> build.log 2>&1
if errorlevel 1 (echo PUBLISH_FAIL > build.done & exit /b 1)
)
"%D%" run --rm -v C:\Users\plex\gb3port:/src -w /src ubuntu:noble bash -c "tr -d '\r' < /src/build/appimage/run_package.sh > /tmp/rk.sh && apt-get update -y && apt-get install -y --no-install-recommends squashfs-tools wget file binutils xvfb libfuse2 libx11-6 libx11-xcb1 libxext6 libxrender1 libxtst6 libxcursor1 libxrandr2 libxi6 libgl1 libegl1 libfontconfig1 libfreetype6 libxkbcommon0 libsm6 libglib2.0-0 libdbus-1-3 && bash /tmp/rk.sh" >> build.log 2>&1
if errorlevel 1 (echo PACKAGE_FAIL > build.done & exit /b 1)
echo OK > build.done
