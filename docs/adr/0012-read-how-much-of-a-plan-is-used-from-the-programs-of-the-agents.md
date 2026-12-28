# 12. Read how much of a plan is used from the programs of the agents

## Status

Accepted

## Context

The agents card should show how much of each plan is used and when it starts over, and also cover Copilot. The services
behind the plans have no public way to ask this for a person's plan. Reading the sign-in that each agent keeps, to ask
in its name, would put those secrets in the hands of Dashy.

## Decision

- Dashy starts the program of each connected agent and asks it. Claude Code has a usage command, Codex a question of its
  app server, and Copilot a question of its headless server. Each uses its own sign-in, which Dashy never sees.
- None of these questions reaches a model. For Claude Code, Dashy checks that no turn was used and picks the lightest
  model, in case the command ever stops being one. The user's settings are left out, so no hook runs.
- Dashy asks only while the card is open, at most every five minutes, and keeps the answers in memory. The program is
  closed right after, or after 30 seconds.
- Copilot is connected with a hooks file of its own, `dashy.json`, removed on disconnect.
- Copilot runs its permission hook before its own rules, even for what the user already allowed, and does not tell the
  two apart. An answer from Dashy would hold back what is already allowed. So Dashy does not use that hook. It hears
  when Copilot asks on its own screen, and the user answers there.

## Consequences

- An agent whose program changes its answer loses its meter until Dashy follows. The rest of the card goes on working.
- Copilot gives the time of the question as the date of the reset, so its meter has none.
- Agents used only inside an editor or a desktop app, with no program of their own on this computer, have no meter.
