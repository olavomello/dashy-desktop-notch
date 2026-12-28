# Puts the app of a disk image in the place of the installed one, once it closes, and opens it again.
# Arguments: <process to wait for> <disk image> <installed app>. The old app comes back when something fails.
set -eu
pid="$1" image="$2" app="$3"
disk="$(mktemp -d)"

finish() {
  hdiutil detach -quiet "$disk" 2> /dev/null || true
  rmdir "$disk" 2> /dev/null || true
  rm -rf "$app.new"
  if [ -e "$app.old" ]; then
    if [ -e "$app" ]; then rm -rf "$app.old"; else mv "$app.old" "$app"; fi
  fi
  open "$app"
}
trap finish EXIT

while kill -0 "$pid" 2> /dev/null; do sleep 0.2; done
hdiutil attach -quiet -nobrowse -readonly -mountpoint "$disk" "$image"
rm -rf "$app.new"
cp -R "$disk/Dashy.app" "$app.new"
codesign --verify --deep --strict "$app.new"
mv "$app" "$app.old"
mv "$app.new" "$app"
