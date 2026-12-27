# Dashy v1 design

**Status:** approved by the Administrator on 2026-12-27, with fluid edges and a movable notch added.

Dashy is one lean notch for Windows with four modules: music, focus and tasks, calendar and a file
shelf. It is built for personal use first. It competes by being small and well made, not by feature count.

## Out of scope for v1

Windows notifications, AI features, song lyrics, weather, a dock and desktop widgets.

## Notch behavior

| State | When | What it shows |
|---|---|---|
| Rest | Default | Small pill with the clock |
| Activity | Music playing, a timer running or a meeting close | Slightly wider pill with one piece of information on each side |
| Open | Pointer rests on it for about 150 ms, or the shortcut is pressed | Panel with the modules |
| Receiving | A file is dragged onto it | Opens directly on the file shelf |
| Collapsed | A window is maximized or fullscreen on the notch's monitor | Thin strip for a maximized window, nothing for fullscreen |

Rules:

- **State precedence:** Receiving, then Open, then Collapsed, then Activity, then Rest. In fullscreen the
  notch is hidden, so only the shortcut can open it.
- **Activity precedence:** a meeting that starts in less than 5 minutes, then a running timer, then music.
- The notch never takes focus when it appears, opens or is clicked. Only typing a task or editing a setting
  takes focus, after the user clicks that field.
- Transparent areas let clicks through to the window behind.
- It appears on the primary monitor. The user can choose another one. If that monitor is unplugged, it
  returns to the primary one.
- Look: black, fluid edges and one accent color.
- **Fluid edges:** the top corners flare outward, so the notch flows out of the screen edge instead of
  looking pasted on. The bottom corners are larger, soft continuous curves, not plain circular arcs. The
  shape stays fluid in every frame of the open and close animation. Starting values from the prototype: a
  12 px flare, and a bottom curve of 62% of the height, up to 30 px.
- **Movable (Phase 6):** the user can press and drag the notch to move it out of the way. It slides along the
  top edge, because its shape is attached to that edge. The position is remembered for each monitor and can
  be reset to the center from the tray menu. A short movement threshold keeps clicks from becoming drags.

## Modules

**Music.** Cover, title, artist, progress and playback controls, read from the Windows media session API.
With several sessions, it follows the one Windows reports as current. With none, the module is hidden.

**Focus and tasks.** Pomodoro, a one-off timer and a simple task list. Timers store their end time, so they
stay correct after sleep or an app restart. A timer that ended while the app was closed appears as finished.

**File shelf.** Stores references to files. It never copies, moves or deletes the originals. Files can be
dragged out to other apps. A file that no longer exists is shown as missing and can be removed from the shelf.

**Calendar.** Upcoming events, a countdown and a "Join" button when the event has a meeting link. It reads
the private Google Calendar iCal link: read only, no login. The last good result stays visible, with its age,
when an update fails. Recurring events and time zones must be correct.

## Architecture

| Project | Responsibility | Depends on |
|---|---|---|
| `Dashy.Core` | States, precedence, timers, tasks, shelf and calendar rules, storage | Nothing from Windows or WPF |
| `Dashy.Windows` | Media, monitors, fullscreen detection, shortcut, startup, secret encryption | `Dashy.Core` |
| `Dashy.App` | WPF window, animations, module views, tray icon, settings | Both |

Data flows one way: `Dashy.Windows` reports system events through interfaces defined in `Dashy.Core`,
`Dashy.Core` decides the state, and `Dashy.App` draws it. User actions go back through `Dashy.Core`.

## Data and privacy

- Settings, tasks and the shelf are local JSON files in the user's application data folder.
- Files are written to a temporary file and then swapped in, so a crash or a full disk does not destroy the
  previous version. An unreadable file is set aside and the app starts with defaults and a visible warning.
- The calendar link is a secret. It is encrypted for the current Windows user and never written to a log,
  an error message or the repository.
- Calendar content is untrusted: size is limited, malformed content fails safely, and "Join" opens only
  `https` links.
- The app makes no network request except to fetch the calendar.

## Errors

A failing module disappears from the notch and is marked in settings. It never takes down the others.
Failures are written to a local log without task text, file names, event details or secrets.

## Testing

- `Dashy.Core` is covered by automated tests, with an injected clock and file system. The project floor is 80%.
- `Dashy.Windows` is tested where possible, with a short manual checklist for the rest.
- `Dashy.App` is checked by hand for focus, click-through, display scaling and a second monitor.

## What the technical proof showed

Measured on the target machine (integrated graphics, 60 Hz, 100% scaling) with a throwaway WPF prototype:

| Check | Result |
|---|---|
| Open and close animation | 55 to 57 frames per second, 6% to 8% of frames late |
| Same window without transparency | 56 frames per second, 6% late, so transparency is not the bottleneck |
| Processor at rest | Close to 0% of one core |
| Music bars animation | 6% to 12% of one core at 60 frames per second, 2% to 5% at 20 |
| Memory | About 105 MB |
| Focus when it appears and opens | Not taken |

The Administrator judged the animation good. Frames were counted as produced by WPF, not as shown on the
display. Not confirmed yet: keeping focus on a real click, file drag, other display scales and a second
monitor. Phase 1 checks the window items and Phase 4 the drag.

The fluid edges were measured afterwards, redrawing the shape in every frame: 56 frames per second and 6%
late, the same as plain rounded corners.

Consequence: continuous animations, such as the music bars, are limited to 20 frames per second.

## Phases

Each phase gets its own implementation plan.

| Phase | Delivers | Done when |
|---|---|---|
| 0. Technical proof | Transparent window prototype | Done, with the open checks above |
| 1. Base | States, monitors, tray icon, shortcut, startup with Windows | A full day of use without getting in the way |
| 2. Music | Full module | Works with Spotify and a browser |
| 3. Focus and tasks | Full module | Timers and tasks survive an app restart |
| 4. File shelf | Drag in and out | Works with Explorer, a browser and email |
| 5. Calendar | Full module | Recurring events and time zones are correct |
| 6. Finish | Movable notch, animation polish, resource use, installer | A week of use without a crash |

## Risks and prerequisites

- **Calendar link:** changes may take time to show, or a Google Workspace administrator may have blocked the
  link. The fallback is signing in through the Google API, which needs its own decision record.
- **Memory:** WPF uses far more than a native app. The goal is near zero processor use at rest, not minimal memory.
- **Verification:** the gate's .NET steps live in a file git ignores, so CI and other checkouts would pass
  without testing anything. CI also runs on Linux, which cannot run WPF tests. Both must be fixed at the
  start of Phase 1, and the CI change needs the Administrator's approval.
