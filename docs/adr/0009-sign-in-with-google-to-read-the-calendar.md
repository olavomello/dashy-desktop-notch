# 9. Sign in with Google to read the calendar

## Status

Accepted

## Context

The private iCal link (ADR 0008) is hard to find, and company accounts often do not show it at all. Connecting a
calendar must be simple for any user, without asking an administrator to change sharing rules.

## Decision

- Settings offer "Sign in with Google" as the main way. The iCal link stays as the way for other calendars.
- The app opens the system browser and receives the answer on a loopback address, with PKCE and a random state.
  It never sees the password.
- It asks for one permission, `calendar.events.owned.readonly`, and reads only the main calendar.
- The refresh token takes the place of the link in the same encrypted file. Access tokens and events stay in
  memory. Disconnecting also revokes the token at Google.
- The requests are written by hand over `HttpClient`. The Google libraries would add several packages for three calls.
- The client identification comes from `src/Dashy.App/google-client.json`, which is not in the repository. A build
  without it works, but offers only the iCal link. Google does not consider the secret of a desktop client
  confidential, since it ships inside the app. It stays out of the repository so that forks use their own.

## Consequences

- Someone has to own a Google Cloud project for the builds that are given to users.
- Until Google verifies the app, users see a warning and the project is limited to 100 users over its lifetime.
  Verification needs a home page, a privacy policy and a verified domain.
- Only the main calendar appears. Showing others needs one more permission.
