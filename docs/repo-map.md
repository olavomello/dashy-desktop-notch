<!-- built-from: a2c72d1 -->
# Repo map

`Dashy.App` draws, `Dashy.Core` decides, `Dashy.Windows` listens to the system.

## Entry points

- `src/Dashy.App/App.xaml.cs`: single instance, creates the services and connects everything.
- `scripts/install.ps1`: installs, updates or removes the app for the current user.
- `scripts/gate.sh`, configured by `.agents/gate.conf`: the one verification command.

## `src/Dashy.Core` (no Windows or WPF)

- `Notch/NotchStateResolver.cs`: state precedence, a pure function of `NotchInputs`.
- `Notch/NotchController.cs`: collects events and raises state changes. `HoverIntent.cs` holds the pointer delays.
- `Notch/NotchPlacement.cs`: which monitor, where on its top edge, and dragging along it.
- `Notch/ActivityResolver.cs`: which module the closed notch shows.
- `Media/`: what is playing and its position over time.
- `Focus/`: `FocusTimer` (Pomodoro and one-off timer, by end time) and `TaskList`.
- `Shelf/FileShelf.cs`: references to files, newest first.
- `Media/SteadyMediaService.cs`: hides the short gap Windows reports between tracks.
- `Calendar/`: `IcsCalendar` (reads iCal text), `RecurrenceRule`, `IcsTime` (time zones), `MeetingLink`, `Agenda`, `GoogleCalendarPage` (settings page and its addresses).
- `Clips/`: `Clip` (what was copied and its kind), `ClipHistory` (order, limits, search) and `PinnedClips` (the only ones saved).
- `Storage/JsonStore.cs`: one value in a local JSON file, with safe writes. `Settings/`: `AppSettings` and `CardTheme`.
- `Platform/`: interfaces implemented by `Dashy.Windows`.
- `Agents/`: events, requests and sessions of coding agents. `AgentHooks.cs`: the entries in their settings files. `AgentLimit.cs`: how much of a plan is used. `AgentReply.cs`: the pieces of an answer.

## `src/Dashy.Windows`

- `MonitorService.cs`, `WindowCoverageService.cs`, `GlobalShortcutService.cs`, `StartupService.cs`.
- `MediaService.cs`: follows the current media session. `PlayerLoop.cs`: one reading at a time, tried again when the player was not ready.
- `VolumeService.cs`: volume of a player in the Windows mixer. `Audio/AudioInterop.cs`: its native declarations.
- `SecretStore.cs`: one secret, encrypted for the current user.
- `AppWindows/CoverageRules.cs`: what counts as maximized or fullscreen. `WindowFilter.cs`: windows to ignore.
- `Agents/AgentPipe.cs`: where agents talk to Dashy. `AgentProcess.cs`: the program and window behind a session. `AgentUsage.cs`: asks each agent for its usage (ADR 0012). `AgentChat.cs`: asks a question, with no tools (ADR 0013). `AgentProgram.cs`: the running program both talk to.
- `WindowPicture.cs`: the picture of one window, only by a click.
- `Interop/`: native declarations and the hidden message window.

## `src/Dashy.Hook`

- `Program.cs`: the console program that agents run. It passes an event to Dashy and prints the answer (ADR 0011).

## `src/Dashy.App`

- `Hosting/NotchHost.cs`: connects services, controller and window. `SettingsSession.cs`: applies and saves changes. `DataFile.cs`: module data, with warnings.
- `Hosting/CalendarSession.cs`: the connected calendar and its updates. `CalendarSource.cs`: iCal link or Google account.
- `Hosting/SignInSession.cs`: the sign-in in progress. `GoogleSignIn.cs`: its steps in the browser. `GoogleApi.cs` and `CalendarDownloader.cs`: the only network access.
- `Shell/NotchShape.cs`: the fluid outline. `NotchLayout.cs`: size of each state. `NotchWindow.xaml`: the notch, which takes focus only while the user types in it.
- `Shell/FileDropTarget.cs`: files dragged in, never as a move. `FileIcon.cs`: Explorer's icon of a file.
- `Shell/ClipboardWatcher.cs`: tells when something is copied, for the clipboard card and while settings wait for the calendar address.
- `Clips/`: the clipboard card. `ClipData.cs` reads and writes the clipboard and leaves out what is private.
- `Agents/`: the agents card. `AgentDesk.cs` holds each request until the user answers. `AgentConnection.cs` changes the files of the agents. `AgentMeters.cs` keeps the usage of each plan. `AskView`, `AskDesk.cs` and `AgentQuestion.cs`: the question field and its answer.
- `Panel/`: the open notch. `INotchModule.cs` is what a module offers to it.
- `Modules/`: one module, its view and its activity view per feature.
- `Shell/Styles.xaml`: buttons, fields and tabs.
- `Themes/CardPalette.cs`: the colors of each theme, given to the app as resources. No view names a color of its own.
- `Settings/SettingsWindow.xaml`: settings. `Strings.cs`: every text shown to the user.

## Notes

- `tests/` mirrors `src/`. The 80% coverage floor is enforced for `Dashy.Core` only.
- Folders named `coverage` are ignored by git, so do not use that name for code.
