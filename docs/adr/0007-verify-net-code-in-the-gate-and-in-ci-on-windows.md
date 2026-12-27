# 7. Verify .NET code in the gate and in CI on Windows

## Status

Accepted

## Context

The gate does not detect .NET, and its configuration file was ignored by git. Other checkouts and CI would
have passed without building or testing anything. CI ran on Linux, which cannot run WPF tests.

## Decision

- `.agents/gate.conf` is committed. It checks formatting, builds with warnings as errors and runs all tests.
- `DASHY_DOTNET` may point to a .NET 10 `dotnet` when the one on `PATH` is older. No machine path is committed.
- Tests use xUnit v3, in the variant that works with `dotnet test`. Coverlet fails the run when line coverage
  of `Dashy.Core` is below 80%.
- CI runs on `windows-latest` with the .NET 10 SDK.
- Packages are restored only from nuget.org, declared in `Directory.Build.props`.

## Consequences

- A passing gate means the code was built and tested, in every checkout.
- Only `Dashy.Core` has an enforced floor. Windows calls and the interface also need manual checks.
- The app itself has no external package. The new packages are used by tests only.
