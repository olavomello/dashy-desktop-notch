# 11. Let coding agents talk to Dashy through their hooks and a local pipe

## Status

Accepted

## Context

The notch should show what Claude Code and Codex are doing and let the user answer when one asks for permission. Both
run a program of the user's choice, a hook, on each event. They send the event to its input and, for a permission
request, read the answer from its output. Neither has another documented way to answer from outside.

## Decision

- A small console program, `Dashy.Hook`, is installed next to the app. Agents run it, and it passes the event to the
  open Dashy through a named pipe of this computer. It is a console program because shells do not wait for the ones
  with windows.
- Only programs of the same Windows user can open the pipe. Nothing goes to the network, and no port is opened.
- Dashy answers only with a click of the user. After 60 seconds, over a fullscreen app, with Dashy closed or on any
  failure it gives no answer, and the agent asks on its own screen as always.
- The request is shown in full, with invisible characters written out. "Allow once" works only after a moment and once
  the end of the request was in sight. What cannot be shown in full, or needs an answer in words, is left to the agent.
- The user connects each agent in the settings. Dashy adds only its own entries to the file of the agent, keeps a copy
  of the file from before, and refuses to change a file it does not understand. Disconnecting and uninstalling take
  the entries out.
- Events stay in memory. Prompts and answers of the agents are not kept, and nothing of them goes to the log.

## Consequences

- Other programs of the same user could also answer or send false events. They can already change the hooks
  themselves, so this gives them nothing new.
- Codex ignores new hooks until the user trusts them there, and again when Dashy moves to another folder.
- While Dashy shows a request of Codex, Codex does not show its own.
- A change in the hooks of either agent can break this. Then the agent goes on asking on its own screen.
