#!/usr/bin/env bash
# Turns a folder with the program in Contents/MacOS into an app for macOS. Used by install.sh and by unix.sh.

make_mac_app() { # <repository> <folder .app>
  local root="$1" app="$2" version
  version="$(tr -d '[:space:]' < "$root/VERSION")"
  mkdir -p "$app/Contents/Resources"
  sips -s format icns "$root/src/Dashy.App/Assets/Mascot/01/Neutral.png" --out "$app/Contents/Resources/Dashy.icns" > /dev/null
  cat > "$app/Contents/Info.plist" << PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleIdentifier</key><string>io.github.olavomello.dashy</string>
  <key>CFBundleName</key><string>Dashy</string>
  <key>CFBundleExecutable</key><string>Dashy.Desktop</string>
  <key>CFBundleIconFile</key><string>Dashy</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>LSMinimumSystemVersion</key><string>14.0</string>
  <key>LSUIElement</key><true/>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSAudioCaptureUsageDescription</key><string>Dashy turns what is said on this Mac into captions, on the Mac itself. Nothing is recorded or sent.</string>
  <key>NSMicrophoneUsageDescription</key><string>Dashy turns what you say into captions, on the Mac itself. Nothing is recorded or sent.</string>
</dict>
</plist>
PLIST
  # Signed without an identity, which Macs with an Apple chip need to open anything at all.
  codesign --force --deep --sign - "$app"
}
