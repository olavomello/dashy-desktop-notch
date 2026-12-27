# 6. Use C# .NET 10 and WPF for the desktop app

## Status

Accepted

## Context

Dashy is a Windows-only notch: a small, always-on-top transparent window with animation, file drag and drop, media control and a calendar. It needs direct access to Windows APIs and precise control over the window.

The options considered were C# with WPF, Tauri (Rust with a web interface) and native Rust.

## Decision

Build the app in C# on .NET 10 with WPF.

Tauri was not chosen because the WebView2 runtime uses more memory and click-through on a transparent window needs workarounds. Native Rust was not chosen because interface work would be much slower.

## Consequences

- Windows APIs, transparent windows and drag and drop are directly available.
- The app runs on Windows only, and building it needs the .NET 10 SDK.
- Smooth animation of a transparent WPF window on integrated graphics is unproven. A technical prototype must confirm it before the modules are built.
- The verification gate does not detect .NET, so its steps are set in `.agents/gate.conf`. That file is ignored by git, so CI and other checkouts need their own setup.
