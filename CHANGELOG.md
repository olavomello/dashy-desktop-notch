# Changelog

All notable changes to this project are documented here.
The format follows Keep a Changelog, and this project adheres to Semantic Versioning.

## [Unreleased]
### Added
- The teleprompter and Listen on macOS and Linux too. Listen needs macOS 14.2 or later, which asks for your permission the first time. On Linux the notch cannot stay out of shared screens.
### Changed
- The packages for Linux also install the two parts of the system that Listen needs, when they are missing.

## [1.2.0] - 2026-12-30
### Added
- Listen: live captions of what is said on this computer, such as a meeting, made on the computer itself with Whisper. Nothing is recorded or sent. The voice model is downloaded the first time.
- Teleprompter: write, paste or drop a text or Word file and read it from the notch, under the camera. The word to say is marked, and you choose the speed, the text size, the lines, a countdown and more. It can stay out of shared screens and recordings.
- A way to report an answer that is not appropriate, next to the answer.
- The version of Dashy, at the end of the settings.
- A package for the Microsoft Store, which will install and update Dashy with no warning once it is published there.
### Changed
- The settings are wider, with a card for each subject.
### Fixed
- A click on a session in Agents opens its exact chat in the apps of Claude and Codex, and no longer says that the window could not be found when it is there.

## [1.1.0] - 2026-12-28
### Added
- The mascot has a film for a Pomodoro with music playing.
### Fixed
- An agent shows up in the notch as soon as it is connected, first as checking, and leaves as soon as it is disconnected.

## [1.0.0] - 2026-12-28
### Added
- Gemini in Agents, through Antigravity: see when a session works and when it is your turn.
- The mascot shows a calendar when you open the calendar.
- Who made Dashy, at the end of the settings.
- Dashy looks for new versions, downloads them by itself and shows a card to update. Settings, tasks and connections stay as they are. Version 0.1.0 does not do this yet, so install this one by hand, over it.
- The mascot plays along when you point at it, gets angry when you poke it too much, and gets bored or falls asleep after five minutes with nothing going on.

### Changed
- The mascot always moves, with a film for each of its states.
- The mascot turns into a splash to change its face.

## [0.1.0] - 2026-12-27
### Added
- Initial project structure from ai-project-starter.
- Notch with a clock that opens on hover or with a global shortcut, turns into a thin strip under maximized windows and hides under fullscreen ones.
- Tray icon and settings for monitor, shortcut and starting with Windows.
- Music module: cover, title, artist, progress and controls for the player Windows reports as current, and a playing indicator on the closed notch.
- Focus and tasks module: Pomodoro, one-off timer and a task list. Timers stay correct after sleep or a restart.
- File shelf: drag files and folders in, and drag them out to other apps. It keeps references only and never moves, copies or deletes the originals.
- Calendar module: coming events of the next 7 days from a private iCal link, a countdown to the next meeting and a button to join it. The link is encrypted for the current Windows user.
- Drag the notch to move it along the top edge. The position is remembered for each monitor and can be reset from the tray menu.
- Script to install, update and remove the app for the current user, and an app icon.
- Easier calendar setup: Dashy opens the right Google Calendar page and connects by itself when the secret address is copied there.
- Sign in with Google to connect the calendar, with permission only to read events. The iCal link stays for other calendars.
- Every text is in English, whatever the Windows language.
- Music player icon always in the notch, and Spotify in a window of Dashy: sign in once, pick a song, close the window and control it from the notch.
- A mascot in the open notch, whose face follows the timer, tasks, calendar and music.
- Clipboard card: what you copied lately as cards that look like the text, link, color, image or file. Search, filter by kind, click to copy, drag out or pin.
- Volume of the player in the music card, with mute and the mouse wheel.
- Ten color themes for the notch, in the settings.
- A soft bell when a timer ends.
- Agents card: what Claude Code and Codex are doing, and their permission requests, which open the notch and can be allowed or denied there. Each agent is connected in the settings.
- The agents card shows how much of each plan is used and when it starts over.
- Copilot in the agents card: its sessions, and a notice when it asks for permission.
- Ask Claude, Codex or Copilot from the notch and read the answer there, with a picture of the window you were using if you attach it. For ChatGPT and Gemini, Dashy copies the question and opens the site.
- First test version for macOS and Linux, with the clock, focus and tasks, calendar, file shelf and themes, and a script to install, update and remove it.
- Installers for Windows, macOS and Linux. Nothing else has to be installed first.

### Fixed
- The music card no longer stops until a restart when a player gives an empty answer. It tries again by itself.
- The cursor of a new task starts where the hint starts, not over it.
