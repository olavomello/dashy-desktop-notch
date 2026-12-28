# 14. Build a separate interface for macOS and Linux with Avalonia

## Status

Accepted

## Context

The Administrator wants Dashy on macOS and Linux. WPF exists only on Windows, and the Windows version is in daily use
and must not change. The rules in `Dashy.Core` already run anywhere.

## Decision

- `Dashy.Desktop` is a second app, made with Avalonia, for macOS and Linux. The Windows app stays on WPF.
- Both share `Dashy.Core`. `Dashy.Desktop` also compiles the files of `Dashy.App` that do not draw anything (texts,
  settings, calendar and sign-in), so there is one copy of each.
- The first version has the clock, focus and tasks, calendar, file shelf and themes. Music, clipboard, agents and the
  global shortcut need a different integration in each system and come later.
- The notch hangs below the menu bar or panel, since that area belongs to the system.
- The access to the calendar stays in a file that only the user can open (mode 600). It is not encrypted, because Linux
  has no store for secrets that is always there. The settings and the privacy policy say so.
- Avalonia sends data about each build by default. The package that does it is left out, and CI turns it off as well.
- `scripts/install.sh` builds on the computer of the user. An app built there opens without Apple's approval.
- CI installs, opens and removes the app on macOS and Linux, and keeps pictures of the screen.

## Consequences

- A change in the look has to be made twice. Rules, texts and colors change in one place.
- On Linux it runs through X11, which most Wayland desktops also offer. Under Wayland the desktop may not let an app
  choose its place on the screen.
- A click on the notch takes the keyboard from the app in use, unlike on Windows.
- There is no ready-made download until there are releases, and one for macOS would need Apple's paid program.
