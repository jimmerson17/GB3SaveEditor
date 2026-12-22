# Builds the Linux AppImage on any machine with Docker (host OS doesn't matter).
# Stage 1: publish self-contained single-file linux-x64 binary
# Stage 2: assemble AppDir, smoke-test under Xvfb, squash into an AppImage
# Stage 3: export target for `docker build --target export --output dist`

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/GB3SaveEditor.App -c Release -r linux-x64 --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o /publish

FROM ubuntu:noble AS package
ENV DEBIAN_FRONTEND=noninteractive
RUN apt-get update && apt-get install -y --no-install-recommends \
        wget ca-certificates file squashfs-tools libfuse2 \
        xvfb libx11-6 libx11-xcb1 libxext6 libxrender1 libxtst6 \
        libxcursor1 libxrandr2 libxi6 libgl1 libegl1 \
        libfontconfig1 libfreetype6 libxkbcommon0 libsm6 libglib2.0-0 libdbus-1-3 \
        locales && rm -rf /var/lib/apt/lists/*

# Extract appimagetool so it can run without FUSE in the container
RUN wget -q https://github.com/AppImage/AppImageKit/releases/download/continuous/appimagetool-x86_64.AppImage \
        -O /tmp/appimagetool.AppImage \
    && chmod +x /tmp/appimagetool.AppImage \
    && cd /tmp && ./appimagetool.AppImage --appimage-extract

RUN mkdir -p /AppDir/usr/bin
COPY --from=build /publish /AppDir/usr/bin
COPY build/appimage/AppRun /AppDir/AppRun
COPY build/appimage/gb3saveeditor.desktop /AppDir/gb3saveeditor.desktop
COPY build/appimage/icon.png /AppDir/gb3saveeditor.png
RUN sed -i 's/\r$//' /AppDir/AppRun \
    && chmod +x /AppDir/AppRun /AppDir/usr/bin/gb3saveeditor

# Smoke test the AppDir under a virtual display: fails the build if the app
# can't initialize (missing native libs etc.) on a plain Linux desktop stack.
RUN GB3_SMOKE=1 xvfb-run -a -s "-screen 0 1024x768x24" /AppDir/AppRun > /smoke.log 2>&1; rc=$?; cat /smoke.log; exit $rc

RUN mkdir -p /out && ARCH=x86_64 /tmp/squashfs-root/AppRun /AppDir /out/GB3SaveEditor-x86_64.AppImage

# Sanity check the finished artifact by extracting it
RUN mkdir /verify && cd /verify && /out/GB3SaveEditor-x86_64.AppImage --appimage-extract \
    && test -x squashfs-root/AppRun \
    && test -x squashfs-root/usr/bin/gb3saveeditor \
    && GB3_SMOKE=1 xvfb-run -a -s "-screen 0 1024x768x24" /verify/squashfs-root/AppRun

FROM scratch AS export
COPY --from=package /out/ /
