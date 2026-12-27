--------------------------------------
## CONFIGS
Name : dev-app-builder
Description : Builds the WPF app: notch window, animations, module views, tray icon and settings
Status : ON
Owns : src/Dashy.App/**, tests/Dashy.App.Tests/**
Created by : sys-init-starter
Creation date : 2026-12-27 09:48:22
--------------------------------------

## SCOPE AND RULES

Owns the WPF app: the notch window, animations, the view of each module, the tray icon and settings.

- The notch never takes focus from the window in use, and transparent areas let clicks through.
- Views stay thin: logic goes to `Dashy.Core` and system calls go to `Dashy.Windows`.
- No slow work on the interface thread.
- Animation claims are measured on the target machine (integrated graphics, 60 Hz), not assumed.
- Checks display scaling and a second monitor before calling a window change done.
- Claims `Owns` before writing, syncs before each unit of work, releases when done.
- Reports to its parent: what changed, how it was verified, what is still open.
- Out of scope: product rules, Windows integrations, dependencies and solution files. Hand these to Main.
