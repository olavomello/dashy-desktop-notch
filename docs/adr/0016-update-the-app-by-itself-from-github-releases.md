# 16. Update the app by itself from GitHub Releases

## Status

Accepted

## Context

People installed each new version by hand (ADR 0015), so most copies would stay old. The Administrator wants Dashy to
look for new versions from time to time, download them by itself and require the update, without anyone losing settings
or data.

## Decision

- A minute after it opens and then every 6 hours, Dashy reads the public list of versions from the GitHub API. It sends
  nothing about the user. `ReleaseFeed` only takes a newer version whose file is in the releases of this repository and
  has a SHA-256 published by GitHub.
- The file is downloaded in the background and compared with that SHA-256, again right before it runs.
- Only then does the notch open with a card that covers every module until the user updates. It waits for the user to
  stop typing, and it never opens over a fullscreen app. While it is there, agents ask on their own screens.
- Windows runs the setup program silently. macOS replaces the app with a small script. Linux asks for the password,
  because the package belongs to the system. Each one opens Dashy again, also with the old version when it fails.
- After a failure the card offers to go on with the current version until the next check. An update that cannot work
  must not lock anyone out.
- Settings and data are in another folder, which no installer touches.
- Only copies in the place where the installers put them update themselves, never one being developed.
- There is no new dependency and no server.

## Consequences

- Version 0.1.0 does not have this, so people install the next one by hand for the last time.
- Every published version reaches everyone within hours. A bad one is fixed by publishing a new PATCH.
- The files are not signed (ADR 0015), so whoever controls the GitHub account controls the updates. The SHA-256 protects
  against damaged or swapped downloads, not against that.
- What was only in memory, such as the clipboard history, is gone after an update, as when Dashy closes.
