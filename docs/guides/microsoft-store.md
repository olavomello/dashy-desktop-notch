# Dashy in the Microsoft Store

How to send Dashy to the Store, and the texts of its page there. Why it works this way: [ADR 0017](../adr/0017-offer-dashy-in-the-microsoft-store.md).

## Once

1. Open <https://storedeveloper.microsoft.com> and choose the individual account, which is free. It asks for a government ID and a selfie. The account belongs to the Administrator, so nobody else can do this step.
2. In Partner Center, go to **Apps and games**, **New product**, **MSIX or PWA app**, and reserve the name `Dashy`. If it is taken, reserve `Dashy Notch` and change `DisplayName` in `scripts/installers/store/AppxManifest.xml`, in both places.
3. In **Product identity**, copy the three values to `scripts/installers/store/identity.json`. They are public, not secrets:

   | Partner Center | identity.json |
   |---|---|
   | Package/Identity/Name | `Name` |
   | Package/Identity/Publisher | `Publisher` |
   | Package/Properties/PublisherDisplayName | `PublisherName` |

## Each version

1. Release the version. Its run of the `installers` workflow makes the package, tries it and keeps it for 7 days as `store-package`. Only the package of a release can sign in to Google.
2. Download it from that run and unzip it: `gh run download <run> --name store-package`.
3. In Partner Center, start a submission, upload `Dashy-Store.msix` in **Packages** and fill in the rest with what is below.
4. Submit. The review may take some days.

The Store does not take the same version twice, nor one that starts with 0.

## Submission

| Field | Value |
|---|---|
| Price | Free |
| Category | Productivity |
| Privacy policy | `https://olavomello.github.io/dashy-desktop-notch/privacy.html` |
| Website | `https://olavomello.github.io/dashy-desktop-notch/` |
| Support | `https://github.com/olavomello/dashy-desktop-notch/issues` |
| Personal data | Yes: the calendar, when connected, is read and stays on the computer |
| Device family | Windows 10 and 11 Desktop |
| Screenshots | `docs/images/store/1-music.png` to `6-agents.png` |
| App tile icon | `docs/images/store/logo.png` |

Answer the age questionnaire as a utility with no user content, purchases or location. It opens websites: Spotify, and the links of meetings.

**Why does it need runFullTrust?**

> Dashy is a desktop app made with WPF. It draws a small panel at the top of the screen, uses a global shortcut, keeps a clipboard history that the user can pause, and lets coding agents installed on the computer report their state to it. These need the access of a desktop app.

**Notes for certification**

> Dashy has no main window. After it opens, a small black notch with a clock is at the top center of the main screen. Move the mouse over it to open the panel. The settings are in its icon in the notification area. No account is needed. The calendar, Spotify and coding agents are optional connections. The music card shows whatever plays on the computer.

## Page of the app

**Short description**

> A lean notch for your desktop, with music, focus, calendar, clipboard, files and coding agents.

**Description**

> Dashy sits at the top of your screen. Point at it and it opens. Move away and it is small again.
>
> It never takes the keyboard from the app you are using, turns into a thin strip over maximized windows and hides under fullscreen ones. Drag it sideways if it is in the way.
>
> A small mascot keeps you company. It listens to music with you, puts on glasses when you focus and falls asleep when nothing happens.
>
> Dashy is free and open source, with no ads and no account. Your data stays on your computer.

**Features**, one per line

> Control the music of any player, and its volume
> Pomodoro timer and a short list of tasks
> Your next events from Google Calendar or any iCal address, with a button to join the meeting
> A history of what you copied, with search, which you can pause
> A shelf to drop files and drag them out later
> See when Claude Code, Codex, Copilot or Gemini needs you, and how much of your plan is used
> 10 color themes
> A global shortcut to open it

**Search terms**: notch, pomodoro, clipboard history, music control, tasks, calendar, file shelf

**Copyright**: Olavo Mello. MIT license.
