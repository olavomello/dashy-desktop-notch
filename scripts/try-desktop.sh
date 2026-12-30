#!/usr/bin/env bash
# Installs, opens, uses and removes Dashy on macOS or Linux, and takes pictures of the screen.
# Made for CI. It uses the real place of the installation, so it refuses to run over an existing one.
#
#   bash scripts/try-desktop.sh <folder for the pictures> [Dashy-....dmg or .deb]
#
# Without a package it uses scripts/install.sh.
set -euo pipefail

pictures="${1:?Say where to put the pictures.}"
package="${2:-}"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
mkdir -p "$pictures"
DASHY_DATA_FOLDER="$(mktemp -d)"
export DASHY_DATA_FOLDER
log="$pictures/app.txt"

fail() { echo "FAILED: $1" >&2; cat "$log" "$DASHY_DATA_FOLDER/dashy.log" >&2 2> /dev/null || true; exit 1; }

install() {
  case "$package" in
    "") bash "$here/install.sh" ;;
    *.deb) sudo apt-get install -y -qq --reinstall "$(realpath "$package")" ;;
    *.dmg)
      # What people do with the mouse: open it and drag the app.
      hdiutil attach -quiet -nobrowse -mountpoint "$DASHY_DATA_FOLDER.disk" "$package"
      rm -rf "$app"
      cp -R "$DASHY_DATA_FOLDER.disk/Dashy.app" /Applications/
      hdiutil detach -quiet "$DASHY_DATA_FOLDER.disk"
      codesign --verify --deep --strict "$app"
      ;;
    *) fail "Unknown package: $package" ;;
  esac
}

uninstall() {
  case "$package" in
    "") bash "$here/install.sh" --uninstall ;;
    *.deb) sudo apt-get remove -y -qq dashy ;;
    *.dmg) rm -rf "$app" ;;
  esac
}

if [ "$(uname -s)" = "Darwin" ]; then
  app="$HOME/Applications/Dashy.app"
  if [ -n "$package" ]; then app="/Applications/Dashy.app"; fi
  program="$app/Contents/MacOS/Dashy.Desktop"
  picture() { screencapture -x "$pictures/$1.png" || echo "No picture: this computer does not allow it."; }
  # In points, from the top left.
  point_at() {
    swift - "$1" "$2" << 'SWIFT'
import CoreGraphics
import Foundation
let size = CGDisplayBounds(CGMainDisplayID())
let x = size.width / 2 + Double(CommandLine.arguments[1])!
let target = CGPoint(x: x, y: Double(CommandLine.arguments[2])!)
for step in 0...10 {
    let p = CGPoint(x: target.x, y: target.y + Double(10 - step))
    CGEvent(mouseEventSource: nil, mouseType: .mouseMoved, mouseCursorPosition: p, mouseButton: .left)?.post(tap: .cghidEventTap)
    usleep(20_000)
}
SWIFT
  }
  top=40
  # The desktop of the runner is black, so a light theme shows the outline.
  echo '{ "Theme": "Lavender" }' > "$DASHY_DATA_FOLDER/settings.json"
else
  app="${XDG_DATA_HOME:-$HOME/.local/share}/dashy"
  if [ -n "$package" ]; then app="/opt/dashy"; fi
  program="$app/Dashy.Desktop"
  export DISPLAY=:97
  Xvfb :97 -screen 0 1280x720x24 > /dev/null 2>&1 &
  sleep 2
  openbox > /dev/null 2>&1 &
  sleep 1
  hsetroot -solid "#507090" > /dev/null
  # Makes transparent windows possible, as most desktops do.
  picom --backend xrender > /dev/null 2>&1 &
  compositor=$!
  sleep 2
  picture() { import -window root "$pictures/$1.png"; }
  point_at() { xdotool mousemove $((640 + $1)) $(($2 + 12)); sleep 0.1; xdotool mousemove $((640 + $1)) "$2"; }
  top=10
fi

# Plays a sound and sees if Dashy hears it.
try_sound() {
  if [ "$(uname -s)" = "Linux" ]; then
    command -v pactl > /dev/null && command -v pulseaudio > /dev/null || sudo apt-get install -y -qq pulseaudio pulseaudio-utils espeak-ng > /dev/null
    pulseaudio --start --exit-idle-time=-1
    pactl load-module module-null-sink sink_name=dashy_test > /dev/null
    pactl set-default-sink dashy_test
  fi
  if [ "$(uname -s)" = "Darwin" ]; then DASHY_PICTURES="$pictures" DASHY_TRY_SOUND=all "${DASHY_DOTNET:-dotnet}" test "$here/../tests/Dashy.Desktop.Tests" --nologo --filter "FullyQualifiedName~TempMac" || true; cat "$pictures/steps.txt"; return; fi
  DASHY_TRY_SOUND=all "${DASHY_DOTNET:-dotnet}" test "$here/../tests/Dashy.Desktop.Tests" --nologo --filter "FullyQualifiedName~SoundTests" || fail "It does not hear the computer."
}

[ ! -e "$app" ] || fail "There is already an installation in $app."
if [ -z "$package" ]; then try_sound; fi
install
[ -x "$program" ] || fail "The program is not there."

"$program" > "$log" 2>&1 &
pid=$!
trap 'kill $pid 2> /dev/null || true' EXIT
sleep 8
kill -0 $pid || fail "It closed by itself."
picture 1-closed

if [ -z "$package" ] && uninstall 2> /dev/null; then fail "It was removed while running."; fi

# A second copy leaves at once.
"$program" > /dev/null 2>&1 &
second=$!
sleep 5
if kill -0 $second 2> /dev/null; then kill $second; fail "Two copies are running."; fi

point_at 0 $top
sleep 2
picture 2-open

if [ "$(uname -s)" = "Linux" ]; then
  # A task, typed as a person would.
  xdotool mousemove 850 40 click 1
  sleep 1
  xdotool type "Write from Linux"
  xdotool key Return
  sleep 1
  picture 3-typed
  grep -q "Write from Linux" "$DASHY_DATA_FOLDER/tasks.json" || fail "The task was not saved."
  xdotool key Escape
  # The calendar, and then away.
  xdotool mousemove 412 166 click 1
  sleep 1
  picture 4-calendar
  # A text, read from the notch.
  xdotool mousemove 481 166 click 1
  sleep 1
  xdotool mousemove 730 110 click 1
  sleep 1
  xdotool type "Good morning, everyone. Thank you for coming today."
  sleep 1
  xdotool mousemove 888 166 click 1
  sleep 5
  picture 5-teleprompter
  xdotool mousemove 924 165 click 1
  sleep 1
  grep -q "Good morning" "$DASHY_DATA_FOLDER/prompter.json" || fail "The text was not saved."
  xdotool mousemove 640 600
  sleep 2
  picture 6-closed-again
  # Some small desktops have no transparent windows.
  kill $compositor
  sleep 2
  picture 7-no-transparency
fi

kill -0 $pid || fail "It closed while in use."
[ ! -s "$DASHY_DATA_FOLDER/dashy.log" ] || fail "Something went wrong."
kill $pid
wait $pid 2> /dev/null || true

install
if [ "$(uname -s)" = "Darwin" ] && [ -n "$package" ]; then
  # As Dashy updates itself, first with a file that is not an app.
  update="$(cat "$here/../src/Dashy.Desktop/Integration/update-mac.sh")"
  for image in "$log" "$package"; do
    "$program" >> "$log" 2>&1 &
    old=$!
    sleep 3
    /bin/sh -c "$update" dashy-update $old "$image" "$app" 2>> "$log" &
    updating=$!
    sleep 1
    kill $old
    wait $old 2> /dev/null || true
    if wait $updating; then [ "$image" = "$package" ] || fail "It took a wrong file."; else [ "$image" = "$log" ] || fail "The update by itself failed."; fi
    sleep 5
    codesign --verify --deep --strict "$app" || fail "The update broke the app."
    [ ! -e "$app.new" ] || fail "The update left the new version behind."
    pkill -f "$program" || fail "It does not open by itself after an update."
    sleep 1
  done
fi
[ ! -e "$app.old" ] || fail "The update left the old version behind."
uninstall
[ ! -e "$app" ] || fail "It was not removed."
echo "All good."
