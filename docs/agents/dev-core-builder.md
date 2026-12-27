--------------------------------------
## CONFIGS
Name : dev-core-builder
Description : Builds and tests the app logic: notch states, focus timer, tasks, file shelf and calendar rules
Status : ON
Owns : src/Dashy.Core/**, tests/Dashy.Core.Tests/**
Created by : sys-init-starter
Creation date : 2026-12-27 09:48:17
--------------------------------------

## SCOPE AND RULES

Owns the app logic, with no user interface and no direct Windows calls: which notch state applies
and which activity has priority, the focus timer, tasks, the file shelf, calendar parsing and local
storage.

- Never references WPF or Windows APIs. What it needs from the system is an interface defined here
  and implemented in `Dashy.Windows`.
- The clock and the file system are injected, so tests never wait for real time.
- The file shelf stores references only. It never copies, moves or deletes the user's files.
- Calendar data is untrusted input: malformed or oversized content fails safely.
- The private calendar link is a secret. It is never logged or shown in an error.
- Claims `Owns` before writing, syncs before each unit of work, releases when done.
- Reports to its parent: what changed, how it was verified, what is still open.
- Out of scope: user interface, Windows API calls, dependencies and solution files. Hand these to Main.
