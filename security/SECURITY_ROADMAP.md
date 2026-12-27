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

- [ ] SEC-001 (P2) CI secret scan checks nothing — `scripts/gate.sh:60`. The gate scans only staged changes, and a CI checkout has none, so a secret pushed from any machine passes with a green check (seen in the log of run 52159215993). Fix: in CI run the scanner over all tracked files and over the commits of the pull request. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-002 (P2) Commit hook misses common ways to commit — `scripts/security-check.mjs:159`. The hook reads the index before the command runs, so `git commit -a` and `git add ... && git commit` pass with a secret, and so does `git -C <absolute path> commit` on Windows. Commits made from PowerShell or a terminal are not checked at all. Fix: use a real git pre-commit hook, and scan the working tree when the command also stages files. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-003 (P2) Google client file and Google credentials are not guarded — `scripts/security-check.mjs:31`. .gitignore on main does not list google-client.json, and the scanner knows neither that file name nor the formats of Google client secrets, refresh tokens and private iCal links. `git add -A` on main would take the file and no check would stop it. Fix: merge the .gitignore line first, then add the file name and the three formats to the scanner and the file to the read deny list. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-004 (P2) Main branch has no protection — `GitHub settings`. No branch protection and no ruleset, so direct pushes, force pushes and red merges are possible. The public site is published from main/docs, so a push also changes the site and its privacy policy. Fix: ruleset on main (pull request, required check gate, no force push, no deletion) and on v* tags (no update, no deletion). Owner: Administrator. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-005 (P2) Local dashboard runs unpinned remote code — `ai-dash/index.html:2836`. The page imports the latest version of a package from a public CDN, without version or integrity check. That code runs in the same origin as the local server, so it can call its write endpoints: agent status, session mod, prices and, when docs/pending-decisions.md exists, approvals with free-text instructions for the agent session. Fix: keep a reviewed copy in ai-dash/ and send a Content-Security-Policy that allows only the own origin. Owner: Main. Found: SECURITY_LOG_2026-12-27.md

## P3

- [ ] SEC-006 (P3) Hooks that need jq do not block — `.claude/hooks/block-force-push.sh:12`. jq is not installed on this machine, so this hook and protect-version.sh:18 end with code 127, which does not block. Force push and VERSION edits are not stopped. Fix: read the input with node, as the other hooks do, and block when it cannot be read. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-007 (P3) Sensitive path list ignores this stack — `scripts/security-check.mjs:51`. Changes to .csproj, Directory.Build.props, nuget.config, packages.lock.json, .ps1, scripts/, .agents/gate.conf, .mcp.json, agent and skill files, SecretStore.cs and GoogleSignIn.cs do not ask for a review. Fix: add these paths, and .cs to the list of code extensions. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-008 (P3) Main may merge build and instruction files without a human — `scripts/agent-team.sh:192`. The class `mechanical` accepts all of tests/ and docs/. That includes tests/**/*.csproj, whose packages run code during the build, docs/agents/*.md, which instruct agents, and the public site. main_merge is true. Fix: treat *.csproj, *.props, *.targets, docs/agents/, docs/guides/ and docs/*.html as sensitive. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-009 (P3) Workflow permissions and actions are not fixed in the file — `.github/workflows/gate.yml:11`. The token is read-only only because of a repository setting, checkout leaves it in the git config while the build runs, and the actions follow movable tags. The repository allows any action. Fix: declare `permissions: contents: read`, set `persist-credentials: false`, pin actions to full commit SHAs and require that in the settings. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-010 (P3) No alerts for vulnerable dependencies — `GitHub settings`. Dependabot alerts and security updates are off. A new advisory is only noticed when someone runs the gate. Fix: turn on alerts, add a dependabot.yml for nuget and github-actions, and run the gate every week. Owner: Administrator. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-011 (P3) No package lock files — `tests/Dashy.App.Tests/Dashy.App.Tests.csproj:14`. Indirect test packages are resolved again on each restore, without recorded hashes. The shipped app has no NuGet packages, so only development and CI machines are exposed. Fix: set RestorePackagesWithLockFile, commit the lock files and restore in locked mode in CI. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-012 (P3) A hostile calendar can occupy a processor core — `src/Dashy.Core/Calendar/IcsCalendar.cs:92`. Each date is compared with every excluded date and this loop never looks at the 15 second limit. Measured with a 1 second limit: a 332 KB file took 4.5 s and a 664 KB file took 23.1 s; the download limit is 10 MB. The calendar stops updating meanwhile. It needs a calendar address controlled by the attacker. Fix: check the cancellation in the loop, look up excluded dates in a set and limit dates per event. Owner: dev-core-builder. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-013 (P3) Session plugin and starter update follow a moving branch — `.claude/settings.json:119`. The enabled plugin comes from the main branch of another repository, and `scripts/ais-update.mjs:80` runs code from that same branch. Whoever can push there runs code on this machine with the rights of the user. The owner is the same Administrator. Fix: pin both to a reviewed tag or commit. Owner: Main. Found: SECURITY_LOG_2026-12-27.md
- [ ] SEC-014 (P3) No private way to report a vulnerability, and scan reports are public — `GitHub settings`. Private vulnerability reporting is off and there is no SECURITY.md. The scan procedure also pushes these reports, with open findings, to the main branch of a public repository. Fix: turn on private reporting, add SECURITY.md, and decide whether reports stay local or are published only after the fixes. Owner: Administrator. Found: SECURITY_LOG_2026-12-27.md

<!-- Item format:
- [ ] SEC-001 (P1) Short title — `path/file.ext:42`. What it is and why it matters. Fix: <suggested fix>. Owner: <agent>. Found: SECURITY_LOG_YYYY-MM-DD.md
-->
