# Decisions

Append only. One line each: `YYYY-MM-DD — decision — reason`.

- 2026-12-27 — C# / .NET 10 / WPF — direct access to Windows APIs and window control (ADR 0006)
- 2026-12-27 — auto_agents: true, main_merge: true — set by the Administrator in AGENT_TEAM.md
- 2026-12-27 — Keep WPF after the technical proof — 55 to 57 frames per second on the target machine and transparency is not the bottleneck (docs/specs/2026-12-27-dashy-v1-design.md)
- 2026-12-27 — .NET checks run in the gate and in CI on Windows, tests use xUnit v3 and Coverlet — a passing gate must mean tested code (ADR 0007)
- 2026-12-27 — Calendar read from the private iCal link with an in-house reader, link encrypted for the current user — no sign-in and no external package (ADR 0008)
- 2026-12-27 — Sign in with Google is the main way to connect the calendar, read-only and without a package — the iCal link is hidden in company accounts (ADR 0009)
- 2026-12-27 — Every text of the app and of its pages is always in English, whatever the Windows language — asked by the Administrator
- 2026-12-27 — Spotify is controlled through Windows, without its Web API — the API needs a Premium account and allows 5 users per app in development mode, and the Windows media session already works for everyone
- 2026-12-27 — Spotify runs in a window of Dashy with WebView2 instead of the browser — asked by the Administrator (ADR 0010)
- 2026-12-27 — (replaced on 2026-12-28: every state is a film now) The mascot uses still images at 256 px with movement made in code — the videos have a white background; the originals stay out of the repository
- 2026-12-27 — The clipboard history stays in memory and only pinned items are saved, encrypted; what apps mark as private is left out — copied text often has passwords
- 2026-12-27 — The music card changes the volume of the player in the Windows mixer, and the one of the computer only when the player is not found there — media sessions offer no volume, and other apps should keep theirs
- 2026-12-27 — Claude Code and Codex talk to Dashy through their hooks, a console helper and a local pipe; Dashy never answers by itself (ADR 0011)
- 2026-12-27 — How much of a plan is used comes from the program of each agent, with its own sign-in; Dashy only hears when Copilot asks, and does not answer for it (ADR 0012)
- 2026-12-27 — Quick questions go through the program of each agent with no tools; ChatGPT and Gemini get a copy and paste (ADR 0013)
- 2026-12-27 — macOS and Linux get an app of their own with Avalonia that shares the rules, while Windows stays on WPF — the Windows version must not change (ADR 0014)
- 2026-12-27 — Installers for each system are made and published by CI, not signed for now — asked by the Administrator, signing needs paid accounts (ADR 0015)
- 2026-12-27 — The films of the mascot are one PNG each with the frames side by side, cut from the videos with a transparent background — WPF cannot play transparent video, and this needs no new dependency
- 2026-12-28 — Gemini is followed through the hooks of Antigravity, which replaced the Gemini CLI for personal accounts in June 2026; it has no hook for permission requests, so Dashy does not answer for it (extends ADR 0011)
- 2026-12-28 — Dashy also goes to the Microsoft Store, as a package the Store signs and updates — asked by the Administrator, no warning and no fee for individuals (ADR 0017)
- 2026-12-30 — Dashy hears the computer through libpulse on Linux and Core Audio taps on macOS, with no new package — ScreenCaptureKit would ask to record the screen (ADR 0019)
