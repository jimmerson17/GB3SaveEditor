#!/bin/bash
# Runs inside the ubuntu container: assemble AppDir, smoke test under Xvfb, squash AppImage.
set -ex
rm -rf /AppDir /tools /tmp/squashfs-root
mkdir -p /AppDir/usr/bin /tools /src/dist

cp -r /src/out/publish/. /AppDir/usr/bin/
cp /src/build/appimage/AppRun /AppDir/AppRun
cp /src/build/appimage/gb3saveeditor.desktop /AppDir/gb3saveeditor.desktop
cp /src/build/appimage/icon.png /AppDir/gb3saveeditor.png
sed -i 's/\r$//' /AppDir/AppRun
chmod +x /AppDir/AppRun /AppDir/usr/bin/gb3saveeditor

# appimagetool (shipped pre-downloaded; extract to run without FUSE)
if [ -f /src/build/appimage/appimagetool-x86_64.AppImage ]; then
  cp /src/build/appimage/appimagetool-x86_64.AppImage /tools/at.AppImage
else
  wget -q https://github.com/AppImage/AppImageKit/releases/download/continuous/appimagetool-x86_64.AppImage -O /tools/at.AppImage
fi
chmod +x /tools/at.AppImage
cd /tools && ./at.AppImage --appimage-extract

# smoke test on a virtual display (catches missing native libs on plain Linux)
GB3_SMOKE=1 xvfb-run -a -s "-screen 0 1024x768x24" /AppDir/AppRun

ARCH=x86_64 /tools/squashfs-root/AppRun /AppDir /src/dist/GB3SaveEditor-x86_64.AppImage

# verify finished artifact boots too
rm -rf /verify && mkdir /verify && cd /verify
/src/dist/GB3SaveEditor-x86_64.AppImage --appimage-extract
GB3_SMOKE=1 xvfb-run -a -s "-screen 0 1024x768x24" /verify/squashfs-root/AppRun
ls -la /src/dist
echo APPIMAGE_DONE
