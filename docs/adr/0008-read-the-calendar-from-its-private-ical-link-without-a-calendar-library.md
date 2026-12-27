# 8. Read the calendar from its private iCal link, without a calendar library

## Status

Accepted

## Context

The calendar module needs upcoming events with repetitions and time zones. The approved design reads the
private iCal link of Google Calendar, which needs no sign-in. The app has no external package so far.

## Decision

- `Dashy.Core` reads iCal text and works out the repetitions itself, for the rules calendar apps create:
  daily, weekly, monthly and yearly, with exceptions, extra dates and changed occurrences.
- Time zones come from Windows through .NET. An event with an unknown zone or an unsupported rule is left out
  and counted, because a wrong time is worse than a missing event.
- The link gives access to the whole calendar, so it is encrypted with the Windows data protection of the
  current user. It never appears in the log, in a message or on the screen after it is saved.
- The app downloads only over https, with limits of 10 MB and 20 seconds. Events are kept in memory only.
- "Join" opens only https links of a fixed list of meeting services.

## Consequences

- No package to update or audit, but the reader is ours to maintain. Tests cover repetitions, daylight saving
  changes and malformed content.
- Changes may take time to appear, because Google updates the link content on its own schedule.
- Anyone who can run programs as the same Windows user could read the link. That is the limit of this protection.
- If the link is not enough one day, signing in through the Google API needs a new decision.
