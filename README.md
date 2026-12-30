<p align="center"><img src="docs/images/mascot.webp" width="140" alt="Dashy mascot"></p>

<h1 align="center">Dashy</h1>

<p align="center"><strong>Your desktop, in sync.</strong><br>A lean notch for Windows with music, focus and tasks, calendar, clipboard, a file shelf, a teleprompter and coding agents. A first test version runs on macOS and Linux.</p>

<p align="center"><a href="https://olavomello.github.io/dashy-desktop-notch/"><img src="https://img.shields.io/badge/Visit_the_website-olavomello.github.io%2Fdashy--desktop--notch-5BE3B0?style=for-the-badge" alt="Visit the website"></a>
  <a href="#install"><img src="https://img.shields.io/badge/Download-Windows%20%7C%20Mac%20%7C%20Linux-0078D4?style=for-the-badge" alt="Download for Windows, Mac and Linux"></a></p>

<p align="center">
  <a href="https://github.com/olavomello/dashy-desktop-notch/releases/latest"><img src="https://img.shields.io/github/v/release/olavomello/dashy-desktop-notch?label=version&color=5BE3B0" alt="Latest version"></a>
  <img src="https://img.shields.io/badge/platform-Windows%20%7C%20macOS%20%7C%20Linux-0078D4" alt="Platform: Windows, macOS and Linux">
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/UI-WPF%20%7C%20Avalonia-0C54C2" alt="UI: WPF and Avalonia">
  <a href="https://github.com/olavomello/dashy-desktop-notch/actions/workflows/gate.yml"><img src="https://github.com/olavomello/dashy-desktop-notch/actions/workflows/gate.yml/badge.svg?branch=main" alt="Gate"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="License: MIT"></a>
</p>

<p align="center">
  <a href="#install">Install</a> |
  <a href="#the-cards">Cards</a> |
  <a href="#the-mascot">Mascot</a> |
  <a href="#themes">Themes</a> |
  <a href="#privacy">Privacy</a> |
  <a href="#development">Development</a>
</p>

<picture>
  <source srcset="docs/images/hero-film.webp" type="image/webp" media="(prefers-reduced-motion: no-preference)">
  <img src="docs/images/hero.webp" width="100%" alt="Dashy, the mascot and the open notch. Your desktop, in sync. Open source for Windows, Linux and macOS">
</picture>

Dashy sits at the top of the screen. Point at it and it opens; move away and it is small again. On Windows, it never takes the keyboard from the app you are using, turns into a thin strip over maximized windows and hides under fullscreen ones.

**Status:** stable on Windows, where every card below works and is in daily use. macOS and Linux have a [first test version](#macos-and-linux) with part of them.

## Install

These links always lead to the [latest version](https://github.com/olavomello/dashy-desktop-notch/releases/latest):

| Your computer | Download |
|---|---|
| Windows 10 (2004) or 11 | **[Dashy-Windows-Setup.exe](https://github.com/olavomello/dashy-desktop-notch/releases/latest/download/Dashy-Windows-Setup.exe)** |
| Mac with an Apple chip (M1 or later) | **[Dashy-Mac-Apple-chip.dmg](https://github.com/olavomello/dashy-desktop-notch/releases/latest/download/Dashy-Mac-Apple-chip.dmg)** |
| Mac with an Intel processor | **[Dashy-Mac-Intel.dmg](https://github.com/olavomello/dashy-desktop-notch/releases/latest/download/Dashy-Mac-Intel.dmg)** |
| Ubuntu, Debian and Linux Mint | **[Dashy-Linux.deb](https://github.com/olavomello/dashy-desktop-notch/releases/latest/download/Dashy-Linux.deb)** |
| Fedora | **[Dashy-Linux.rpm](https://github.com/olavomello/dashy-desktop-notch/releases/latest/download/Dashy-Linux.rpm)** |

Nothing else has to be installed first. The files are not signed, so Windows and macOS do not know them and ask once:

- **Windows:** on "Windows protected your PC", click **More info** and then **Run anyway**.
- **macOS:** drag Dashy to Applications and open it. Click **Done** on the warning, then go to System Settings, **Privacy & Security**, and click **Open Anyway**. It needs macOS 14 or later.

Dashy looks for new versions, downloads them and asks you to update. Your settings and tasks are kept. Only version 0.1.0 does not do this: install the new one over it.

### macOS and Linux

They have a first test version, with part of the cards:

| | Windows | macOS and Linux |
|---|---|---|
| Clock, focus and tasks, calendar, file shelf, themes | Yes | Yes |
| Teleprompter and Listen, the live captions | Yes | From the next version |
| Teleprompter out of shared screens | Yes | Only on macOS, and some programs may still show it |
| Music, clipboard, agents | Yes | Not yet |
| Global shortcut | Yes | Not yet |
| Strip over maximized windows, hiding under fullscreen ones | Yes | Not yet |
| Keeps the keyboard in the app you are using | Yes | No, a click on the notch takes it |

Every change is built, installed and opened on macOS and on Linux with X11 by the automated checks. Listen needs macOS 14.2 or later, which asks for your permission, and PulseAudio or PipeWire on Linux. It was not tried yet on a real Mac. Dashy has not been used day to day on them yet, and on some Wayland desktops the notch may not stay at the top. Please [report what goes wrong](https://github.com/olavomello/dashy-desktop-notch/issues).

<a id="build-it-yourself"></a>
<details>
<summary><strong>Build it yourself</strong></summary>

**Windows.** You need Windows 10 (2004) or 11, [Git](https://git-scm.com/download/win) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). No administrator rights are needed. In PowerShell:

```powershell
git clone https://github.com/olavomello/dashy-desktop-notch.git
cd dashy-desktop-notch
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
```

The script builds the app, copies it to `%LOCALAPPDATA%\Programs\Dashy` and adds a Start menu shortcut.

| To | Do |
|---|---|
| Update | `git pull`, then run the script again |
| Remove | Run the script with `-Uninstall` |
| Use another folder | Add `-Destination <folder>` |
| Use another `dotnet` | Add `-Dotnet <path>` |

**macOS and Linux.** You need `git` and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). It does not need `sudo`. In a terminal:

```bash
git clone https://github.com/olavomello/dashy-desktop-notch.git
cd dashy-desktop-notch
bash scripts/install.sh
```

On macOS the app goes to `~/Applications/Dashy.app`. On Linux it goes to `~/.local/share/dashy` and shows up in the menu of apps. To update, run `git pull` and the script again. To remove it, run the script with `--uninstall`.

</details>

## Use

- **Open it** by resting the pointer on it, or with `Ctrl+Alt+D`. The shortcut can be changed in the settings.
- **Move it** by dragging any empty area along the top edge. Each monitor remembers its own place.
- **Settings**, centering and Exit are in the tray icon menu. On macOS and Linux, they are also in the menu of the notch itself, with a right click.

## The cards

![The six cards of Dashy](docs/images/cards.webp)

| Card | What it does |
|---|---|
| **Music** | Shows and controls the current player, volume included. Opens Spotify in a window of its own, without the browser |
| **Focus and tasks** | Pomodoro, one-off timer and a task list, with a soft bell when time is up |
| **Calendar** | Coming events from Google or an iCal address, with a button to join meetings |
| **File shelf** | Drop files on the notch and drag them out later. It keeps references only and never moves the originals |
| **Clipboard** | What you copied lately, as cards you can search, filter, pin, drag out or click to copy again |
| **Teleprompter** | Reads your text or Word file under the camera, at your speed, with the word to say marked. It can stay out of shared screens |
| **Listen** | Live captions of what is said on the computer, such as a meeting. They are made on the computer itself and nothing is recorded |
| **Agents** | What Claude Code, Codex, Copilot and Gemini are doing, how much of each plan is used, permission requests, and quick questions |

<details>
<summary><strong>Connect a calendar</strong></summary>

To connect a Google calendar, open Settings and choose **Sign in with Google**. Dashy asks only to read events, and disconnecting removes the access. Other calendars can be connected with an iCal address.

The sign-in needs a Google client of your own when you build the app. Create an OAuth client of the type "Desktop app" in Google Cloud, with the Google Calendar API enabled, and save the downloaded file as `src/Dashy.App/google-client.json`. Git ignores it. Without it, only the iCal address is offered.

</details>

<details>
<summary><strong>Connect your coding agents</strong></summary>

To connect Claude Code, Codex, Copilot or Gemini, open Settings and choose **Connect**. Dashy adds itself to the hooks of the agent and keeps a copy of that file. Codex also asks you to trust the new hooks. A request that you do not answer in 60 seconds is asked by the agent itself, as always. Requests of Copilot show up in the notch and are answered in Copilot. Gemini connects through Antigravity, its coding agent: you see when a session works and when it is your turn, and answer its requests there.

</details>

<details>
<summary><strong>Ask a quick question</strong></summary>

To ask something, click the field at the top of the card, choose who answers and press Enter. The camera attaches a picture of the window you were using, which you see before sending. Claude, Codex and Copilot answer in the notch through their own programs, count against your plan and can only talk: they get no tools. For ChatGPT and Gemini, Dashy copies the question and opens the site.

</details>

## The mascot

It lives in the open notch, always moves and shows what is going on:

- **Working with you:** focus, music, both at once, the last minute of a timer, a meeting about to start, an agent that asks, and files being dropped.
- **On its own:** it plays along when you point at it, gets angry when you poke it too much, and gets bored or falls asleep after five quiet minutes.

## Themes

![Two themes of the notch and the settings window](docs/images/themes.webp)

Ten of them: Classic, Lavender, Olive, Ocean, Forest, Plum, Terracotta, Mocha, Rose and Sand. [Try them on the website](https://olavomello.github.io/dashy-desktop-notch/#themes).

## Privacy

Dashy has no server and no account. Settings, tasks and lists stay on your computer. Only what you connect or ask for uses the network: the calendar, Spotify and the agents, each through its own service. Besides that, Dashy asks GitHub whether there is a new version, and downloads the voice model of Listen once, if you agree. Your questions are kept only in memory, and so is the clipboard history, except for what you pin. Details are in the [privacy policy](https://olavomello.github.io/dashy-desktop-notch/privacy.html).

## Development

**Stack:** C# / .NET 10 / WPF on Windows / Avalonia on macOS and Linux

**Prerequisites:** Windows, the .NET 10 SDK, `git` and `node` 18 or newer. Shell scripts (`scripts/*.sh`) need `bash`; on Windows use **Git Bash** (the `bash` on PATH in PowerShell is the WSL stub and fails with `execvpe(/bin/bash) failed`).

| Task | Command |
|---|---|
| Get the packages | `dotnet restore` |
| Stop commits with exposed secrets (once per clone) | `git config core.hooksPath scripts/git-hooks` |
| Run locally | `dotnet run --project src/Dashy.App` |
| Build | `dotnet build` |
| Test | `dotnet test` |

| Variable | Use |
|---|---|
| `DASHY_DOTNET` | Path of the .NET 10 `dotnet` for `scripts/gate.sh`, when the one on `PATH` is older |
| `DASHY_DATA_FOLDER` | Folder for settings, module data and the log, instead of `%APPDATA%\Dashy` |

### Verify your work

`scripts/gate.sh` is the single verification command: format, lint, types, tests and the version gate in one run. Humans and agents both run it before every commit.

```bash
bash scripts/gate.sh             # everything
bash scripts/gate.sh --release   # plus release-mode checks
```

### Project layout

| Path | What it is |
|---|---|
| `AGENTS.md` | Binding rules for every agent. Section 0 holds this project's name, purpose, stack and knobs |
| `CLAUDE.md` | One line importing `AGENTS.md` for Claude Code |
| `AGENT_TEAM.md` | How agents create and coordinate other agents |
| `src/` | The app: `Dashy.Core` (rules), `Dashy.Windows` (system integration), `Dashy.Hook` (what connected agents run), `Dashy.App` (interface on Windows), `Dashy.Desktop` (interface on macOS and Linux) |
| `tests/` | Automated tests, one project for each part of the app |
| `docs/` | Task taxonomy, ADRs (`docs/adr/`), agent definitions (`docs/agents/`), guides (`docs/guides/`) |
| `scripts/` | The gate, agent-team tooling, the execution log and report, ADR and skill helpers |
| `ai-dash/` | Static monitoring dashboard for agents, tokens and work done |
| `.claude/` | Claude Code settings, hooks and skills |
| `.github/workflows/` | CI that runs the gate |
| `VERSION`, `CHANGELOG.md` | SemVer source of truth and the Keep a Changelog history |

### How we work

- **Rules first.** Agents read `AGENTS.md` and only open `docs/agents/*` and `docs/guides/*` when the task touches that area.
- **One verification path.** Nothing is "done" until `scripts/gate.sh` passes.
- **Decisions are written down.** Architectural changes get an ADR: `node scripts/adr.mjs new "<title>"` (see `docs/adr/`).
- **Versioning is SemVer.** `VERSION` and release entries in `CHANGELOG.md` are owned by the main agent and the administrator; record user-visible changes under `[Unreleased]`.
- **Agents work in isolation.** Parallel agents claim disjoint files or use their own worktree (`bash scripts/agent-team.sh list`).

### Monitoring

Every gate run is logged locally and aggregated for the dashboard:

```bash
node scripts/ai-dash.mjs   # serves ai-dash/ on 127.0.0.1, with a Settings area
```

`ai-dash/` is also a plain static site, so it can be deployed (for example on Vercel) as an internal monitoring page. See `ai-dash/README.md`.

## Contributing

1. Branch from `main` following the branch model in `AGENTS.md` section 0.
2. Make a focused change and add or update tests.
3. Run `bash scripts/gate.sh` until it passes.
4. Add a line under `[Unreleased]` in `CHANGELOG.md` for anything user-visible.
5. Open a pull request.

## License

[MIT](LICENSE)

---

<p align="center"><sub>Powered by <a href="https://github.com/olavomello/ai-project-starter"><strong>AIS</strong></a> — AI Project Starter</sub></p>
