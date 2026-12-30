# 19. Hear the computer on macOS and Linux without new packages

## Status

Accepted

## Context

The teleprompter and Listen came first to Windows (ADR 0018). The rules, the voice reader and the settings already had no
Windows code, but each system has its own way to hear what it plays, and the logic of the card was tied to WPF.

## Decision

- What the card does is in `PrompterSession` and `ListenSession`, with no interface code. `Dashy.Desktop` compiles the same
  files, as it does with the others (ADR 0014). Each app only draws.
- Linux: the monitor of the default output, through `libpulse`, which also talks to PipeWire. The library is called directly.
- macOS: Core Audio taps, from macOS 14.2. ScreenCaptureKit was left out: it asks for permission to record the whole
  screen, and asks again from time to time. A tap asks only for the sound.
- No new package. A small resampler in the core brings any rate to the 16 kHz that Whisper needs.
- Each package has only the Whisper files of its own system, in the three systems, by a rule next to `Dashy.Speech`.
- The notch stays out of recordings with the window setting of macOS. Linux has nothing like it, and the settings say so.

## Consequences

- When the user refuses the permission, macOS gives silence and no error. While nothing is said, the card asks to look at it, and the settings say where it is.
- The app is not signed with an identity (ADR 0015), so macOS may ask for the permission again after an update.
- Newer versions of macOS let some programs record a window that asked to stay out, so the settings promise less than on Windows.
- Linux needs `libpulse` and `libgomp`. The .deb and .rpm declare them, so the system installs what is missing, also in an
  update. Built from the source without them, the card says so and the rest goes on.
- `scripts/try-desktop.sh` plays a tone on Linux and checks that it is heard. On macOS nobody is there to allow it, so it
  only gets ready to listen. Neither says anything about real meetings or real sound cards.
