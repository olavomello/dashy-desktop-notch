#!/usr/bin/env bash
# Installs, updates or removes Dashy on macOS and Linux, for the current user only. Never needs sudo.
#
#   bash scripts/install.sh               build and install, or update
#   bash scripts/install.sh --uninstall   remove the app and keep settings and tasks
#
# DASHY_DOTNET: full path of dotnet, when the one on PATH is older than .NET 10.
set -euo pipefail

fail() { echo "$1" >&2; exit 1; }

id="io.github.olavomello.dashy"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
dotnet="${DASHY_DOTNET:-dotnet}"

case "$(uname -m)" in
  x86_64) cpu="x64" ;;
  arm64 | aarch64) cpu="arm64" ;;
  *) fail "Dashy does not run on $(uname -m) processors." ;;
esac

case "$(uname -s)" in
  Darwin)
    system="osx"
    app="$HOME/Applications/Dashy.app"
    programs="Contents/MacOS"
    marker="Contents/Resources/.dashy-install"
    login="$HOME/Library/LaunchAgents/$id.plist"
    data="$HOME/Library/Application Support/Dashy"
    ;;
  Linux)
    system="linux"
    app="${XDG_DATA_HOME:-$HOME/.local/share}/dashy"
    programs="."
    marker=".dashy-install"
    login="${XDG_CONFIG_HOME:-$HOME/.config}/autostart/dashy.desktop"
    data="${XDG_CONFIG_HOME:-$HOME/.config}/Dashy"
    menu="${XDG_DATA_HOME:-$HOME/.local/share}/applications/dashy.desktop"
    ;;
  *) fail "This script is for macOS and Linux. On Windows, use scripts\\install.ps1." ;;
esac

new="$app.new"
old="$app.old"

is_ours() { [ -f "$1/$marker" ]; }

# Only ever deletes a folder that this script made.
remove_ours() {
  [ -e "$1" ] || return 0
  is_ours "$1" || fail "$1 was not made by this script. Move it away and try again."
  rm -rf "$1"
}

assert_not_running() {
  if ps -A -o command= | grep -F "$app/" | grep -qF "Dashy.Desktop"; then
    fail "Dashy is running. Exit it from its menu and try again."
  fi
}

build() {
  mkdir -p "$new/$(dirname "$marker")"
  touch "$new/$marker"
  "$dotnet" publish "$root/src/Dashy.Desktop/Dashy.Desktop.csproj" --configuration Release \
    --runtime "$system-$cpu" --self-contained --output "$new/$programs" --nologo \
    || { remove_ours "$new"; fail "The build failed. Nothing was installed."; }
}

finish_mac() {
  local version
  version="$(tr -d '[:space:]' < "$root/VERSION")"
  sips -s format icns "$root/src/Dashy.App/Assets/Mascot/01/Neutral.png" --out "$new/Contents/Resources/Dashy.icns" > /dev/null
  cat > "$new/Contents/Info.plist" << PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleIdentifier</key><string>$id</string>
  <key>CFBundleName</key><string>Dashy</string>
  <key>CFBundleExecutable</key><string>Dashy.Desktop</string>
  <key>CFBundleIconFile</key><string>Dashy</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>LSUIElement</key><true/>
  <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST
  # Signed for this computer only. An app built here does not need Apple's approval to open.
  codesign --force --deep --sign - "$new"
}

# Escapes a path for the command line of a desktop entry.
quoted() { printf '"%s"' "$(printf '%s' "$1" | sed -e 's/[\\"`$]/\\&/g' -e 's/\\/\\\\/g' -e 's/%/%%/g')"; }

add_to_menu() {
  cp "$root/src/Dashy.App/Assets/Mascot/01/Neutral.png" "$new/dashy.png"
  mkdir -p "$(dirname "$menu")"
  cat > "$menu" << ENTRY
[Desktop Entry]
Type=Application
Name=Dashy
Comment=Focus, tasks, calendar and files at the top of the screen
Exec=$(quoted "$app/Dashy.Desktop")
Icon=$app/dashy.png
Terminal=false
Categories=Utility;
ENTRY
}

install_app() {
  if [ -e "$app" ] && ! is_ours "$app"; then
    fail "$app was not made by this script. Move it away and try again."
  fi

  remove_ours "$new"
  build
  if [ "$system" = "osx" ]; then finish_mac; else add_to_menu; fi

  # The old version leaves only when the new one is ready.
  remove_ours "$old"
  if [ -e "$app" ]; then mv "$app" "$old"; fi
  mv "$new" "$app"
  remove_ours "$old"
  if [ "$system" = "osx" ]; then
    echo "Installed in $app. Open Dashy from the Applications folder in your home, or with: open \"$app\""
  else
    echo "Installed in $app. Open Dashy from the menu of apps."
  fi
}

uninstall_app() {
  is_ours "$app" || fail "There is no installation in $app."
  rm -f "$login"
  if [ "$system" = "linux" ]; then rm -f "$menu"; fi
  remove_ours "$app"
  echo "Removed. Your settings and tasks are still in $data."
}

case "${1:-}" in
  "") assert_not_running; install_app ;;
  --uninstall) assert_not_running; uninstall_app ;;
  *) fail "Unknown option: $1" ;;
esac
