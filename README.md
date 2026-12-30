# AI Jargon Bingo

A native Windows game (C#, XAML, WinUI 3) for learning AI vocabulary. Read a
clue, pick the matching term on a 3 × 3 board and make a bingo. It works offline,
in English and French, with no account and no live AI calls.

![Play hub](docs/screenshots/current/02-play-hub.png)

More [current screenshots](docs/screenshots/current/README.md).

## Features

- Ten levels of nine questions each, 90 in total.
- **Classic** mode (three in a row) and **Full board** mode (all nine tiles).
- Hints, retries, scores and best scores; progress and unfinished rounds are
  saved locally.
- **Learn more** after each correct answer: an explanation, an example, a
  caution and a source reference, readable offline.
- A first-run Welcome screen with Byte, the mascot, and a practice tile that does
  not affect progress. **Settings → How to play** reopens it.
- Glossary with search, a progress screen, light/dark/system themes and optional
  sounds (off by default).
- Optional sharing: copy the result, save a PNG, or open LinkedIn or X.

## Levels

| # | Theme | # | Theme |
|---|---|---|---|
| 1 | AI basics | 6 | How language models work |
| 2 | AI tools | 7 | Better answers with sources |
| 3 | Better prompts | 8 | Data and privacy |
| 4 | Spot mistakes | 9 | Evaluate AI output |
| 5 | AI agents | 10 | Agents in practice |

Finishing a level in Classic unlocks the next one and Full board for that level.
A score starts at 100, minus 10 per wrong answer and 5 per hint.

## Build, test and run

You need Windows 10 (10.0.17763) or later and the .NET 10 SDK.

```powershell
dotnet test tests\AIJargonBingo.Tests\AIJargonBingo.Tests.csproj --configuration Release
dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true
```

Keep `-p:SelfContained=true` for Release: without it the trimmed build fails with
`NETSDK1102`. The app is packaged (MSIX), so run the `AIJargonBingo.App` project
from Visual Studio with its package launch profile rather than starting the
`.exe` directly.

## Project layout

| Path | Contents |
|---|---|
| `src\AIJargonBingo.Core` | Game rules, models and `Content\questions.json` |
| `src\AIJargonBingo.App` | WinUI 3 interface, services, assets and translations |
| `tests\AIJargonBingo.Tests` | xUnit tests |
| `docs` | Architecture, screenshots and release notes |

See the [architecture overview and diagrams](docs/architecture.md).

[![Architecture](docs/architecture.svg)](docs/architecture.md)

## Privacy

Settings and progress are stored in `progress.json` in the app's local profile.
Gameplay sends nothing to a server. Sharing happens only when you choose it.
See the [draft privacy text](docs/release-readiness.md#draft-privacy-text--review-before-publication).

The Partner Center identity differs from the earlier development identity.
Windows uses a separate app profile for the new identity; old saves are not
automatically migrated and remain in the old profile.

## Known limitations

- The questions, sources and French text have not had a qualified independent
  review.
- Narrator, high contrast, reduced motion, 200% text size, touch and
  disconnected offline use have not been verified.
- The package is unsigned and is not ready for Microsoft Store submission.
  See [release readiness](docs/release-readiness.md).

## Sounds

The short WAV tones are original synthesized sine waves generated for this
project. They are played locally and follow Windows audio volume and mute.