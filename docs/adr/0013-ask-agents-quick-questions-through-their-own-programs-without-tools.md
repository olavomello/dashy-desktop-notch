# 13. Ask agents quick questions through their own programs, without tools

## Status

Accepted

## Context

The user wants to ask something from the notch and read the answer there, with a picture of the window they were using
when that helps. Asking the services directly needs a paid key. ChatGPT and Gemini have no official way to be asked from
another app with a person's plan.

## Decision

- Dashy starts the program of Claude Code, Codex or Copilot for each question, as it does for the usage (ADR 0012), and
  closes it after the answer. The program uses its own sign-in and the question counts against the plan.
- The agent can only answer. Claude Code and Copilot start with no tools. In Codex every ability is turned off, the
  servers the user added are disabled for that conversation, and it is read-only and never asks. Checked with a server
  that records what each program sends: the list of tools is empty.
- The question goes through the input of the program, never on its command line, where a shell or another program could
  read it. Hooks of Dashy stay quiet in programs that Dashy starts.
- For ChatGPT and Gemini, Dashy copies the question and opens the site for the user to paste it.
- A picture is taken only by a click, of one window, with the way Windows offers for that. The user sees exactly what is
  sent, and it goes only with the question. Questions, answers and pictures stay in memory.
- What the picture says is untrusted. With no tools, the worst it can do is change the answer.

## Consequences

- Claude Code and Codex keep no record of the conversation. Copilot always writes one, so Dashy deletes it afterwards.
  If that fails, it stays in the history of Copilot.
- Each question starts a new conversation, and takes a few seconds more than in the app of the agent.
- An agent whose program changes stops answering here until Dashy follows. The rest of the card goes on working.
- Windows that protect their content come out black.
