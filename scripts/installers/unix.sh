#!/usr/bin/env bash
# Makes what people download for macOS (.dmg) or Linux (.deb and .rpm). They do not need .NET.
#
#   bash scripts/installers/unix.sh <folder for the result>
#
# macOS: for the kind of processor of this Mac. Linux: needs dpkg-deb and rpmbuild.
set -euo pipefail

output="${1:?Say where to put the result.}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
. "$root/scripts/installers/mac-app.sh"
version="$(tr -d '[:space:]' < "$root/VERSION")"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "$output"
output="$(cd "$output" && pwd)"

publish() { # <runtime> <folder>
  "${DASHY_DOTNET:-dotnet}" publish "$root/src/Dashy.Desktop/Dashy.Desktop.csproj" --configuration Release \
    --runtime "$1" --self-contained --output "$2" --nologo "-p:Version=$version" -p:DebugType=none
}

make_dmg() {
  local cpu="arm64" name="Dashy-Mac-Apple-chip"
  if [ "$(uname -m)" = "x86_64" ]; then cpu="x64" name="Dashy-Mac-Intel"; fi
  publish "osx-$cpu" "$work/disk/Dashy.app/Contents/MacOS"
  make_mac_app "$root" "$work/disk/Dashy.app"
  ln -s /Applications "$work/disk/Applications"
  cat > "$work/disk/Read me.txt" << 'TEXT'
1. Drag Dashy to Applications.
2. Open Dashy from Applications. The first time, macOS says it could not verify it. Click Done.
3. Open System Settings, then Privacy & Security. Go down to Security and click Open Anyway.

You do this only once. macOS asks because Dashy is not registered with Apple.
To exit Dashy, click it with the right button.
TEXT
  hdiutil create -volname Dashy -srcfolder "$work/disk" -format UDZO -ov -quiet "$output/$name.dmg"
}

# The files of both Linux packages, as they end up on the computer.
make_linux_tree() {
  local tree="$1"
  publish linux-x64 "$tree/opt/dashy"
  mkdir -p "$tree/usr/share/applications" "$tree/usr/share/icons/hicolor/256x256/apps" "$tree/usr/share/doc/dashy"
  cp "$root/src/Dashy.App/Assets/Mascot/01/Neutral.png" "$tree/usr/share/icons/hicolor/256x256/apps/dashy.png"
  cp "$root/LICENSE" "$tree/usr/share/doc/dashy/copyright"
  cat > "$tree/usr/share/applications/dashy.desktop" << 'ENTRY'
[Desktop Entry]
Type=Application
Name=Dashy
Comment=Focus, tasks, calendar and files at the top of the screen
Exec=/opt/dashy/Dashy.Desktop
Icon=dashy
Terminal=false
Categories=Utility;
ENTRY
  chmod -R u=rwX,go=rX "$tree"
}

make_deb() { # <tree>
  mkdir -p "$1/DEBIAN"
  cat > "$1/DEBIAN/control" << CONTROL
Package: dashy
Version: $version
Architecture: amd64
Maintainer: Olavo Mello <olavomello@users.noreply.github.com>
Homepage: https://olavomello.github.io/dashy-desktop-notch/
Section: utils
Priority: optional
Installed-Size: $(du -sk "$1/opt" | cut -f1)
Depends: libc6, libstdc++6, libgomp1, libpulse0, libfontconfig1, libx11-6, libice6, libsm6, libssl3t64 | libssl3, libicu78 | libicu77 | libicu76 | libicu74 | libicu72 | libicu70
Description: Your desktop, in sync
 A small notch at the top of the screen with a focus timer, tasks, your
 calendar and a shelf for files.
CONTROL
  dpkg-deb --root-owner-group --build "$1" "$output/Dashy-Linux.deb"
  rm -r "$1/DEBIAN"
}

make_rpm() { # <tree>
  cat > "$work/dashy.spec" << 'SPEC'
%global __os_install_post %{nil}
%global _build_id_links none
%global debug_package %{nil}
Name: dashy
Version: %{app_version}
Release: 1
Summary: Your desktop, in sync
License: MIT
URL: https://olavomello.github.io/dashy-desktop-notch/
AutoReqProv: no
Requires: glibc, libstdc++, libgomp, pulseaudio-libs, fontconfig, libX11, libICE, libSM, openssl-libs, libicu
%description
A small notch at the top of the screen with a focus timer, tasks, your calendar and a shelf for files.
%install
cp -a %{tree}/. %{buildroot}/
%files
/opt/dashy
/usr/share/applications/dashy.desktop
/usr/share/icons/hicolor/256x256/apps/dashy.png
/usr/share/doc/dashy
SPEC
  rpmbuild -bb --quiet --target x86_64 --define "_topdir $work/rpm" --define "app_version $version" --define "tree $1" "$work/dashy.spec"
  cp "$work"/rpm/RPMS/x86_64/dashy-*.rpm "$output/Dashy-Linux.rpm"
}

if [ "$(uname -s)" = "Darwin" ]; then
  make_dmg
else
  make_linux_tree "$work/tree"
  make_deb "$work/tree"
  make_rpm "$work/tree"
fi
ls -lh "$output"
