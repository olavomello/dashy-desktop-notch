# 17. Offer Dashy in the Microsoft Store

## Status

Accepted

## Context

The setup program is not signed, so Windows warns whoever downloads it (ADR 0015). The Microsoft Store signs what it
offers and asks individuals for no fee. The Administrator wants Dashy there, next to the download of the website.

## Decision

- `scripts/installers/store.ps1` makes an MSIX package from the same build. The Store signs it, so ours is not signed.
- The same program runs in both. `StorePackage` tells whether it came from the Store, and only this changes:
  - Starting with Windows uses the startup task of the package, because the Run key would stay inside it.
  - Agents call `Dashy.Hook.exe` through an execution alias, because the folder of a package changes with each version.
  - Dashy does not update itself. The Store does (ADR 0016 is only for the setup program).
- The package asks for `runFullTrust`, as every desktop app does, and for `globalMediaControl`, for the music card.
- CI signs a copy with a certificate of its own to install, open, use and remove it. A person sends it to the Store.

## Consequences

- People who install from the Store get no warning and need no update card.
- Windows keeps the data of the Store copy apart and deletes it with the app. An existing setup copy keeps its own data,
  and only one of the two opens at a time.
- The Store removes an app without letting it clean up, so the settings ask people to disconnect the agents before.
- Every version has to be sent to the Store by hand and passes its review.
