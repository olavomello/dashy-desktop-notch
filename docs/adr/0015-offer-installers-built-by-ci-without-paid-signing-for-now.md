# 15. Offer installers built by CI, without paid signing for now

## Status

Accepted

## Context

Dashy could only be installed from the source, with Git, the .NET SDK and a terminal. The Administrator wants people
without technical knowledge to install it easily on Windows, macOS and Linux.

## Decision

- One file for each system, with .NET inside: a setup program made with Inno Setup for Windows, a disk image for each
  kind of Mac, and `.deb` and `.rpm` packages for Linux.
- The setup program is for the current user, needs no administrator rights and uses the folder of `scripts/install.ps1`.
- `.github/workflows/installers.yml` makes them, and installs, opens, updates and removes each one on a clean computer.
  A version tag publishes them in GitHub Releases with their checksums, marked as a pre-release.
- They are not signed for now. Signing needs paid accounts in the name of the Administrator. The website shows how to
  open Dashy the first time.
- The file for the Google sign-in (ADR 0009) comes from a secret of the repository, and only when a version is published.

## Consequences

- Windows and macOS warn before the first start. Signing later changes only the workflow.
- Whoever takes the installer apart can read the Google client. That is expected in desktop apps, and it gives no access
  to anyone's calendar.
- Links to a pre-release name the version, so the website changes with each release until Dashy leaves this phase.
- There are no automatic updates. People install the new version over the old one.
- Linux on ARM still installs from the source.
