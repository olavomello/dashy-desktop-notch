# 18. Make captions on the computer with Whisper

## Status

Accepted

## Context

Listen shows what is said in a meeting as captions. Windows 11 has live captions of its own, but no official way to read
them, and nothing like it that works the same in macOS and Linux. The Administrator does not want to depend on Windows for this.
Online services would send meetings to other companies.

## Decision

- Use Whisper through `Whisper.net` 1.9.6 (MIT), in a project of its own, `Dashy.Speech`, with no Windows code.
- The voice model is not in the installer. Dashy downloads it when the user asks to listen and agrees, from an exact version
  in Hugging Face, and keeps it only when its hash is the expected one.
- Two models: `base` (60 MB) by default and `small` (190 MB) as Accurate. On a 2020 laptop with no graphics card,
  6 seconds of speech took 0.7 s with the first and 2.6 s with the second.
- Each reading covers only the sound there is, and not 30 seconds as usual. This makes it many times faster.
- A small second model (Silero) finds speech, so silence and music are not read. Sentences are cut at pauses.
- Each system hears in its own way behind `ISoundSource`. Windows comes first, with its own audio interface and no other library.
- Sound stays in memory for seconds. Captions stay in memory, about 1200 letters. Nothing is written or sent.

## Consequences

- Captions arrive about a second late and correct themselves while a sentence goes on.
- It uses about two processor cores while it listens. Slower computers read less often.
- It needs Microsoft Visual C++ 2022 and a processor with AVX2. Without them, the card says so and the rest goes on.
- macOS and Linux need their own way to hear the computer before they get Listen. macOS asks the user for permission.
