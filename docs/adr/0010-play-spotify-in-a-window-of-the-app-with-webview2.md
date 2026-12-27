# 10. Play Spotify in a window of the app with WebView2

## Status

Accepted

## Context

Music must work without the browser and without installing another app. The Spotify Web API and its playback kit need
a Premium account and allow five users while the app is in development mode, so they cannot serve every user.

## Decision

- "Open Spotify" shows Spotify's own website, unchanged, in a window of the app, with the `Microsoft.Web.WebView2`
  package. It is the first package of the app. The component it needs is already part of Windows 11.
- The user signs in on Spotify's page. The app runs no script there and reads nothing from it.
- The notch shows and controls the song through the Windows media session, as with any other player.
- Closing the window hides it, so the music goes on. Ten minutes after the music stops, Spotify is closed for good.
- Only Spotify and its sign-in pages open in that window. Other links go to the browser. The page gets no access to
  the app, the camera, the microphone or the location.

## Consequences

- Spotify uses several hundred megabytes of memory while it runs, and disk space for its cache.
- Free accounts work, with Spotify's ads and limits.
- Spotify's terms neither allow nor forbid this clearly. Ask Spotify before offering the app to many people.
- Google may refuse its sign-in inside another app. Users can sign in to Spotify with an email code instead.
- On Windows 10 the user may need to install WebView2.
