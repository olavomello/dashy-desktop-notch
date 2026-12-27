# Security roadmap

Kept by the `sys-security-check` agent (`docs/agents/sys-security-check.md`). It is incremental: every scan
updates it, never replaces it. Items are ordered by priority, highest first, and keep their ID across scans.
`- [ ]` is open, `- [x]` is resolved (kept, with the log that closed it). Scan reports are the
`SECURITY_LOG_<date>.md` files next to this one. Secret values never appear here: only where, what type and how long.

Priorities: **P0** exposed secret or active exploit, **P1** critical, **P2** high, **P3** medium and hardening.

## P0

_nothing open_

## P1

_nothing open_

## P2

- [x] SEC-002 (P2) Commit hook misses common ways to commit — `scripts/git-hooks/pre-commit:4`. A git hook now stops secrets from any tool, the earlier bypasses are blocked, and the hook is active in the main working folder. Fix: done, a git hook enabled with core.hooksPath. Owner: Main. Found: SECURITY_LOG_2026-12-27.md. Closed by: SECURITY_LOG_2026-12-27_1509.md
- [x] SEC-005 (P2) Local dashboard runs unpinned remote code — `ai-dash/index.html:2839`. The external script is gone, and the running dashboard sends a Content-Security-Policy that blocks other sites. The risk of it coming back is SEC-017. Fix: done, script removed and policy added. Owner: Main. Found: SECURITY_LOG_2026-12-27.md. Closed by: SECURITY_LOG_2026-12-27_1509.md
- [x] SEC-001 (P2) CI secret scan checks nothing — `scripts/gate.sh:60`. The gate scans only staged changes, and a CI checkout has none, so a secret pushed from any machine passes with a green check (seen in the log of run 52159215993). Fix: in CI run the scanner over all tracked files and over the commits of the pull request. Owner: Main. Found: SECURITY_LOG_2026-12-27.md. Closed by: SECURITY_LOG_2026-12-27_1454.md
- [x] SEC-003 (P2) Google client file and Google credentials are not guarded — `scripts/security-check.mjs:31`. .gitignore on main does not list google-client.json, and the scanner knows neither that file name nor the formats of Google client secrets, refresh tokens and private iCal links. `git add -A` on main would take the file and no check would stop it. Fix: merge the .gitignore line first, then add the file name and the three formats to the scanner and the file to the read deny list. Owner: Main. Found: SECURITY_LOG_2026-12-27.md. Closed by: SECURITY_LOG_2026-12-27_1454.md
- [x] SEC-004 (P2) Main branch has no protection — `GitHub settings`. No branch protection and no ruleset, so direct pushes, force pushes and red merges are possible. The public site is published from main/docs, so a push also changes the site and its privacy policy. Fix: ruleset on main (pull request, required check gate, no force push, no deletion) and on v* tags (no update, no deletion). Owner: Administrator. Found: SECURITY_LOG_2026-12-27.md. Closed by: SECURITY_LOG_2026-12-27_1454.md

## P3

- [ ] SEC-006 (P3) Hooks that need jq do not block — `.claude/hooks/block-force-push.sh:12`. jq is not installed on this machine, so this hook and protect-version.sh:18 end with code 127, which does not block. Force push and VERSION edits are not stopped. Fix: read the input with node, as the other hooks do, and block when it cannot be read. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-007 (P3) Sensitive path list ignores this stack — `scripts/security-check.mjs:56`. Changes to .csproj, Directory.Build.props, nuget.config, packages.lock.json, .ps1, scripts/, .agents/gate.conf, .mcp.json, agent and skill files, SecretStore.cs and GoogleSignIn.cs do not ask for a review. Fix: add these paths, and .cs to the list of code extensions. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-008 (P3) Main may merge build and instruction files without a human — `scripts/agent-team.sh:192`. The class `mechanical` accepts all of tests/ and docs/. That includes tests/**/*.csproj, whose packages run code during the build, docs/agents/*.md, which instruct agents, and the public site. main_merge is true. Fix: treat *.csproj, *.props, *.targets, docs/agents/, docs/guides/ and docs/*.html as sensitive. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-009 (P3) Repository accepts unpinned actions — `GitHub settings`. The workflow file is fixed: read-only permissions, no stored credentials and actions pinned to a commit. The repository still allows any action and does not require a pin, so a later change could undo it unnoticed. Fix: require full commit SHAs and limit the allowed actions in the Actions settings. Owner: Administrator. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-010 (P3) No alerts for vulnerable dependencies — `GitHub settings`. Dependabot alerts and security updates are off. A new advisory is only noticed when someone runs the gate. Fix: turn on alerts, add a dependabot.yml for nuget and github-actions, and run the gate every week. Owner: Administrator. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-011 (P3) No package lock files — `tests/Dashy.App.Tests/Dashy.App.Tests.csproj:14`. Indirect test packages are resolved again on each restore, without recorded hashes. The shipped app has no NuGet packages, so only development and CI machines are exposed. Fix: set RestorePackagesWithLockFile, commit the lock files and restore in locked mode in CI. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-012 (P3) A hostile calendar can occupy a processor core — `src/Dashy.Core/Calendar/IcsCalendar.cs:92`. Each date is compared with every excluded date and this loop never looks at the 15 second limit. Measured with a 1 second limit: a 332 KB file took 4.5 s and a 664 KB file took 23.1 s; the download limit is 10 MB. The calendar stops updating meanwhile. It needs a calendar address controlled by the attacker. Fix: check the cancellation in the loop, look up excluded dates in a set and limit dates per event. Owner: dev-core-builder. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-013 (P3) Session plugin and starter update follow a moving branch — `.claude/settings.json:121`. The enabled plugin comes from the main branch of another repository, and `scripts/ais-update.mjs:80` runs code from that same branch. Whoever can push there runs code on this machine with the rights of the user. The owner is the same Administrator. Fix: pin both to a reviewed tag or commit. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-014 (P3) No private way to report a vulnerability — `GitHub settings`. Private vulnerability reporting is off and there is no SECURITY.md. The other half is decided: the Administrator chose to publish the first report. Fix: turn on private reporting and add SECURITY.md. Owner: Administrator. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-015 (P3) Version tags are not protected — `GitHub settings`. Split from SEC-004: the ruleset covers only main, so a v* tag can be moved or deleted, although the project rules call tags immutable. There are no tags yet. Fix: a ruleset on v* tags that blocks updates and deletion. Owner: Administrator. Found: SECURITY_LOG_2026-12-27_1454.md
- [ ] SEC-016 (P3) Scan procedure still pushes reports straight to main — `docs/agents/sys-security-check.md:128`. Main now accepts only pull requests, so the step fails and a report could stay unpublished. The step also gives no moment for the Administrator to decide on publishing open findings. Fix: deliver the report through a pull request that Main opens after that decision. Owner: Main. Found: SECURITY_LOG_2026-12-27_1454.md
- [ ] SEC-017 (P3) Next starter update can bring the remote script back — `scripts/ais-update.mjs:80`. The main branch of the starter still has the external script in its dashboard page and no Content-Security-Policy in its server, so an update can undo the fix of SEC-005. Fix: make the same correction in the starter, and until then check both files after every update. Owner: Main. Found: SECURITY_LOG_2026-12-27_1509.md

<!-- Item format:
- [ ] SEC-001 (P1) Short title — `path/file.ext:42`. What it is and why it matters. Fix: <suggested fix>. Owner: <agent>. Found: SECURITY_LOG_YYYY-MM-DD.md
-->
