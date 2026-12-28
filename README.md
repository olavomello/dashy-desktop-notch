# Dashy

> Lean notch for Windows with music, focus and tasks, calendar, clipboard and a file shelf

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![UI: WPF](https://img.shields.io/badge/UI-WPF-0C54C2)
![Platform: Windows](https://img.shields.io/badge/platform-Windows-0078D4)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

**Stack:** C# / .NET 10 / WPF

**Status:** in development. All v1 modules are in place and being tried out in daily use.

## Contents

- [Getting started](#getting-started)
- [Verify your work](#verify-your-work)
- [Project layout](#project-layout)
- [How we work](#how-we-work)
- [Monitoring](#monitoring)
- [Contributing](#contributing)
- [License](#license)

## Getting started

**Prerequisites:** Windows, the .NET 10 SDK, `git` and `node` 18 or newer. Shell scripts (`scripts/*.sh`) need `bash`; on Windows use **Git Bash** (the `bash` on PATH in PowerShell is the WSL stub and fails with `execvpe(/bin/bash) failed`).

```bash
git clone https://github.com/olavomello/windows-free-notch.git
cd windows-free-notch
```


| Task | Command |
|---|---|
| Install | `dotnet restore` |
| Stop commits with exposed secrets (once per clone) | `git config core.hooksPath scripts/git-hooks` |
| Run locally | `dotnet run --project src/Dashy.App` |
| Build | `dotnet build` |
| Test | `dotnet test` |

### Install for daily use

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
```

It builds the app, copies it to `%LOCALAPPDATA%\Programs\Dashy` and adds a Start menu shortcut. Run it again to update, or with `-Uninstall` to remove it. Use `-Destination` for another folder and `-Dotnet` for another `dotnet`.

### Use

Open the notch by resting the pointer on it or with `Ctrl+Alt+D`. Drag it by any empty area to move it along the top edge. Settings, centering and Exit are in the tray icon menu. Settings also has ten color themes.

| Module | What it does |
|---|---|
| Music | Opens Spotify in a window of its own, without the browser, and shows and controls it or any other player, volume included |
| Focus and tasks | Pomodoro, one-off timer and a task list |
| Calendar | Coming events from Google or an iCal address, with a button to join meetings |
| Clipboard | What you copied lately, as cards you can search, filter, pin, drag out or click to copy again |
| Agents | What Claude Code, Codex and Copilot are doing, how much of each plan is used, permission requests to allow or deny in the notch, and quick questions |
| File shelf | Drop files on the notch and drag them out later. It keeps references only |

To connect a Google calendar, open Settings and choose **Sign in with Google**. Dashy asks only to read events, and disconnecting removes the access. Other calendars can be connected with an iCal address.

The sign-in needs a Google client of your own when you build the app. Create an OAuth client of the type "Desktop app" in Google Cloud, with the Google Calendar API enabled, and save the downloaded file as `src/Dashy.App/google-client.json`. Git ignores it. Without it, only the iCal address is offered.

To connect Claude Code, Codex or Copilot, open Settings and choose **Connect**. Dashy adds itself to the hooks of the agent and keeps a copy of that file. Codex also asks you to trust the new hooks. A request that you do not answer in 60 seconds is asked by the agent itself, as always. Requests of Copilot show up in the notch and are answered in Copilot.

To ask something, click the field at the top of the card, choose who answers and press Enter. The camera attaches a picture of the window you were using, which you see before sending. Claude, Codex and Copilot answer in the notch through their own programs, count against your plan and can only talk: they get no tools. For ChatGPT and Gemini, Dashy copies the question and opens the site.

The calendar is the only thing Dashy reads from the network. Everything else stays on the computer.

| Variable | Use |
|---|---|
| `DASHY_DOTNET` | Path of the .NET 10 `dotnet` for `scripts/gate.sh`, when the one on `PATH` is older |
| `DASHY_DATA_FOLDER` | Folder for settings, module data and the log, instead of `%APPDATA%\Dashy` |

## Verify your work

`scripts/gate.sh` is the single verification command: format, lint, types, tests and the version gate in one run. Humans and agents both run it before every commit.

```bash
bash scripts/gate.sh             # everything
bash scripts/gate.sh --release   # plus release-mode checks
```

## Project layout

| Path | What it is |
|---|---|
| `AGENTS.md` | Binding rules for every agent. Section 0 holds this project's name, purpose, stack and knobs |
| `CLAUDE.md` | One line importing `AGENTS.md` for Claude Code |
| `AGENT_TEAM.md` | How agents create and coordinate other agents |
| `src/` | The app: `Dashy.Core` (rules), `Dashy.Windows` (system integration), `Dashy.Hook` (what connected agents run), `Dashy.App` (interface) |
| `tests/` | Automated tests, one project for each part of the app |
| `docs/` | Task taxonomy, ADRs (`docs/adr/`), agent definitions (`docs/agents/`), guides (`docs/guides/`) |
| `scripts/` | The gate, agent-team tooling, the execution log and report, ADR and skill helpers |
| `ai-dash/` | Static monitoring dashboard for agents, tokens and work done |
| `.claude/` | Claude Code settings, hooks and skills |
| `.github/workflows/` | CI that runs the gate |
| `VERSION`, `CHANGELOG.md` | SemVer source of truth and the Keep a Changelog history |

## How we work

- **Rules first.** Agents read `AGENTS.md` and only open `docs/agents/*` and `docs/guides/*` when the task touches that area.
- **One verification path.** Nothing is "done" until `scripts/gate.sh` passes.
- **Decisions are written down.** Architectural changes get an ADR: `node scripts/adr.mjs new "<title>"` (see `docs/adr/`).
- **Versioning is SemVer.** `VERSION` and release entries in `CHANGELOG.md` are owned by the main agent and the administrator; record user-visible changes under `[Unreleased]`.
- **Agents work in isolation.** Parallel agents claim disjoint files or use their own worktree (`bash scripts/agent-team.sh list`).

## Monitoring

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
