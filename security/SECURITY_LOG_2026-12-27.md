# Security scan 2026-12-27

First full scan of Dashy. It covers the app, the scripts, the local dashboard, the CI, the GitHub settings, the
dependencies, the public site and the whole git history. It found no exposed secret. It lists 5 high (P2) and
9 medium or hardening (P3) items, plus a proposal of what the CI should check. Nothing was changed.

- scanned-commit: e62290b2b4449fb6717deb42001889fe454a5c75
- also scanned: 5866a774c27a384c35be0366043da1e1dcc3c8db (feat/google-sign-in, pull request 8), as a difference against the commit above
- started: 2026-12-27 14:27

## Scope and method

- `node scripts/security-check.mjs --tracked`: no finding.
- Git history: 361 file versions and the messages of 33 commits on every branch, with the rules of the scanner plus Google client secrets,
  Google tokens and private iCal links. One match, in an old version of `tests/Dashy.Windows.Tests/SecretStoreTests.cs:7`
  (rule hardcoded-secret, 52 characters). It is the same invented example link that the file has today, not a secret.
- `src/Dashy.App/google-client.json`: ignored on the pull request 8 branch and never in the history. Its content was not opened.
- Read by hand: network, calendar reader, sign-in, encrypted storage, shelf, clipboard, log, startup, installer, hooks, scripts,
  local dashboard server, workflow and site.
- Packages, direct and indirect: none with a known vulnerability, none deprecated. This machine has no NuGet source configured, and without one
  the command always answers "none", so it was repeated with `--source https://api.nuget.org/v3/index.json` and
  tested with a package known to be vulnerable.
- The hooks were tested in a throwaway repository with invented values. SEC-012 was measured in a separate program.
- Reused from earlier logs: nothing, this is the first one.

## Findings

### SEC-001 (P2) CI secret scan checks nothing

- Where: `scripts/gate.sh:60`
- What and why: The gate scans only staged changes, and a CI checkout has none, so a secret pushed from any machine passes with a green check (seen in the log of run 52159215993).
- Suggested fix: in CI run the scanner over all tracked files and over the commits of the pull request.
- Owner: Main

### SEC-002 (P2) Commit hook misses common ways to commit

- Where: `scripts/security-check.mjs:159`
- What and why: The hook reads the index before the command runs, so `git commit -a` and `git add ... && git commit` pass with a secret, and so does `git -C <absolute path> commit` on Windows. Commits made from PowerShell or a terminal are not checked at all.
- Suggested fix: use a real git pre-commit hook, and scan the working tree when the command also stages files.
- Owner: Main

### SEC-003 (P2) Google client file and Google credentials are not guarded

- Where: `scripts/security-check.mjs:31`
- What and why: .gitignore on main does not list google-client.json, and the scanner knows neither that file name nor the formats of Google client secrets, refresh tokens and private iCal links. `git add -A` on main would take the file and no check would stop it.
- Suggested fix: merge the .gitignore line first, then add the file name and the three formats to the scanner and the file to the read deny list.
- Owner: Main

### SEC-004 (P2) Main branch has no protection

- Where: `GitHub settings`
- What and why: No branch protection and no ruleset, so direct pushes, force pushes and red merges are possible. The public site is published from main/docs, so a push also changes the site and its privacy policy.
- Suggested fix: ruleset on main (pull request, required check gate, no force push, no deletion) and on v* tags (no update, no deletion).
- Owner: Administrator

### SEC-005 (P2) Local dashboard runs unpinned remote code

- Where: `ai-dash/index.html:2836`
- What and why: The page imports the latest version of a package from a public CDN, without version or integrity check. That code runs in the same origin as the local server, so it can call its write endpoints: agent status, session mod, prices and, when docs/pending-decisions.md exists, approvals with free-text instructions for the agent session.
- Suggested fix: keep a reviewed copy in ai-dash/ and send a Content-Security-Policy that allows only the own origin.
- Owner: Main

### SEC-006 (P3) Hooks that need jq do not block

- Where: `.claude/hooks/block-force-push.sh:12`
- What and why: jq is not installed on this machine, so this hook and protect-version.sh:18 end with code 127, which does not block. Force push and VERSION edits are not stopped.
- Suggested fix: read the input with node, as the other hooks do, and block when it cannot be read.
- Owner: Main

### SEC-007 (P3) Sensitive path list ignores this stack

- Where: `scripts/security-check.mjs:51`
- What and why: Changes to .csproj, Directory.Build.props, nuget.config, packages.lock.json, .ps1, scripts/, .agents/gate.conf, .mcp.json, agent and skill files, SecretStore.cs and GoogleSignIn.cs do not ask for a review.
- Suggested fix: add these paths, and .cs to the list of code extensions.
- Owner: Main

### SEC-008 (P3) Main may merge build and instruction files without a human

- Where: `scripts/agent-team.sh:192`
- What and why: The class `mechanical` accepts all of tests/ and docs/. That includes tests/**/*.csproj, whose packages run code during the build, docs/agents/*.md, which instruct agents, and the public site. main_merge is true.
- Suggested fix: treat *.csproj, *.props, *.targets, docs/agents/, docs/guides/ and docs/*.html as sensitive.
- Owner: Main

### SEC-009 (P3) Workflow permissions and actions are not fixed in the file

- Where: `.github/workflows/gate.yml:11`
- What and why: The token is read-only only because of a repository setting, checkout leaves it in the git config while the build runs, and the actions follow movable tags. The repository allows any action.
- Suggested fix: declare `permissions: contents: read`, set `persist-credentials: false`, pin actions to full commit SHAs and require that in the settings.
- Owner: Main

### SEC-010 (P3) No alerts for vulnerable dependencies

- Where: `GitHub settings`
- What and why: Dependabot alerts and security updates are off. A new advisory is only noticed when someone runs the gate.
- Suggested fix: turn on alerts, add a dependabot.yml for nuget and github-actions, and run the gate every week.
- Owner: Administrator

### SEC-011 (P3) No package lock files

- Where: `tests/Dashy.App.Tests/Dashy.App.Tests.csproj:14`
- What and why: Indirect test packages are resolved again on each restore, without recorded hashes. The shipped app has no NuGet packages, so only development and CI machines are exposed.
- Suggested fix: set RestorePackagesWithLockFile, commit the lock files and restore in locked mode in CI.
- Owner: Main

### SEC-012 (P3) A hostile calendar can occupy a processor core

- Where: `src/Dashy.Core/Calendar/IcsCalendar.cs:92`
- What and why: Each date is compared with every excluded date and this loop never looks at the 15 second limit. Measured with a 1 second limit: a 332 KB file took 4.5 s and a 664 KB file took 23.1 s; the download limit is 10 MB. The calendar stops updating meanwhile. It needs a calendar address controlled by the attacker.
- Suggested fix: check the cancellation in the loop, look up excluded dates in a set and limit dates per event.
- Owner: dev-core-builder

### SEC-013 (P3) Session plugin and starter update follow a moving branch

- Where: `.claude/settings.json:119`
- What and why: The enabled plugin comes from the main branch of another repository, and `scripts/ais-update.mjs:80` runs code from that same branch. Whoever can push there runs code on this machine with the rights of the user. The owner is the same Administrator.
- Suggested fix: pin both to a reviewed tag or commit.
- Owner: Main

### SEC-014 (P3) No private way to report a vulnerability, and scan reports are public

- Where: `GitHub settings`
- What and why: Private vulnerability reporting is off and there is no SECURITY.md. The scan procedure also pushes these reports, with open findings, to the main branch of a public repository.
- Suggested fix: turn on private reporting, add SECURITY.md, and decide whether reports stay local or are published only after the fixes.
- Owner: Administrator

## Checked and in order

- Calendar download: only https, no user in the address, 20 s and 10 MB limits, no cookies.
- Links to meetings: only https and known hosts, on the default port. The browser is opened only with https.
- The calendar link and the Google authorization are encrypted for the Windows user. The log records only the kind of error.
- Pull request 8: listener only on 127.0.0.1, random state compared in constant time, PKCE S256, 5 minute limit, one read-only permission,
  no redirects on requests that carry a token, fixed text in the answer page.
- Shelf: keeps references, never moves or opens files. Covers of songs have a size limit.
- Clipboard: read only after the user asks to connect, until it connects or the settings window closes.
- Installer: no administrator rights, only deletes folders it made itself.
- Dashboard server: only on 127.0.0.1, its write endpoints check host, origin, content type and an extra header.
- A package with a known vulnerability already fails the build, because audit warnings are treated as errors (tested with the same settings).
- GitHub: secret scanning and push protection are on, the workflow token is read-only, there are no repository secrets, and the site uses https without scripts.

Note for pull request 8, not a finding: when Google cannot be reached while disconnecting, the authorization is erased from the computer
but stays in the Google account, and only the log records it. A message with the link to the account connections would help.

## Proposal for the CI

1. Add a `security` job, on every pull request, on pushes to main and on tags:
   - `node scripts/security-check.mjs --tracked`, which should also fail on secret file names (today only the staged mode checks them);
   - a new `--range <base>..<head>` mode that scans the added lines of each commit, so a secret added and removed inside the same pull request is still found.
2. In the workflow: `permissions: contents: read`, `persist-credentials: false`, and actions pinned to a commit. The ones in use on 2026-12-27 were
   checkout `11d5960a326750d5838078e36cf38b85af677262` (v4) and setup-dotnet `26b0ec14cb23fa6904739307f278c14f94c95bf1` (v5).
3. A weekly `schedule`, so the gate reports new advisories in packages without a commit. The build already fails on them.
4. Lock files, and a restore with `--locked-mode` before the gate.
5. CodeQL for C# and for actions, weekly and on pull requests. It is free for public repositories and needs `security-events: write` in its own job only.
6. After that, a ruleset on main that requires the `gate` and `security` checks, and one that protects `v*` tags.

```yaml
permissions:
  contents: read
jobs:
  security:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@11d5960a326750d5838078e36cf38b85af677262 # v4
        with:
          fetch-depth: 0
          persist-credentials: false
      - run: node scripts/security-check.mjs --tracked
      - if: github.event_name == 'pull_request'
        env:
          BASE: ${{ github.event.pull_request.base.sha }}
          HEAD: ${{ github.event.pull_request.head.sha }}
        run: node scripts/security-check.mjs --range "$BASE..$HEAD" # mode to be added
```

## Skills installed

None.

## Not checked

- The app was not started, so the sign-in and the installer were read, not run.
- The Google Cloud project (consent screen, client type, quotas) and the account security of the owner.
- The code of the external plugin and of the starter repository.
- The uncommitted starter update in the main working folder, including `scripts/security-score.mjs`.
- File versions and commits that exist only outside this clone, such as deleted remote branches.
