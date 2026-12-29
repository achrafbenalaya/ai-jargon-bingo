# Architecture

AI Jargon Bingo is a native, offline Windows game. It has no server, account or
live AI service. Question content ships inside the app and progress stays in the
app's local profile.

![Architecture diagram](architecture.svg)

A raster copy for slides is available as [architecture.png](architecture.png).

## Projects

| Project | Target | Responsibility |
|---|---|---|
| `src\AIJargonBingo.Core` | `net10.0` | Game rules, question content and validation, progress and round models, source-generated JSON. No UI dependency. |
| `src\AIJargonBingo.App` | `net10.0-windows10.0.26100.0` (minimum 10.0.17763.0) | Packaged WinUI 3 interface, localization, themes, mascot, sounds, local persistence and sharing. |
| `tests\AIJargonBingo.Tests` | `net10.0` | xUnit tests for Core and for the app services that do not need a UI. |

`MainPage` is a single page that switches between panels. The `NavigationView`
exposes Play, Glossary, Progress and Settings.

## Components

```mermaid
flowchart TB
    subgraph App["AIJargonBingo.App (WinUI 3)"]
        Page["MainPage panels"]
        Byte["FeedbackMascot (Byte)"]
        Store["LocalProgressStore"]
        Sound["FeedbackSoundPlayer"]
        Share["ShareContent"]
    end
    subgraph Core["AIJargonBingo.Core"]
        Loader["QuestionLoader"]
        Engine["GameEngine"]
        Models["PlayerProgress / RoundState"]
        Practice["PracticeExercise"]
    end
    Questions[("questions.json")] --> Loader --> Engine
    Page --> Engine
    Page --> Practice
    Page --> Byte
    Page --> Sound
    Page --> Share
    Engine <--> Models
    Page --> Store
    Store <--> Save[("progress.json")]
    Share -. "only on request" .-> Outside["Clipboard / PNG file / browser"]
```

## Screen flow

```mermaid
flowchart TD
    Launch["Launch: load questions and progress"] --> Check{"Welcome already dismissed?"}
    Check -- "no (first run)" --> Welcome["Welcome with Byte and practice tile"]
    Check -- yes --> Hub["Play hub"]
    Welcome --> Board["Board"]
    Welcome --> Hub
    Hub -- "start or resume" --> Board
    Board --> Results["Results"]
    Results -- "next level / Full board" --> Board
    Results --> Hub
    Results --> ShareScreen["Share"]
    Nav["Navigation"] --> Glossary
    Nav --> Progress
    Nav --> Settings
    Settings -- "How to play" --> Welcome
```

The practice exercise on the Welcome screen never changes progress, scores,
unlocks or an unfinished round.

## Round state

```mermaid
stateDiagram-v2
    [*] --> Asking: Start or Resume
    Asking --> Asking: wrong tile (-10) or hint (-5)
    Asking --> Explained: correct tile
    Explained --> Asking: Next clue
    Explained --> Complete: See results (winning line or full board)
    Complete --> [*]
```

- **Classic:** any of the eight three-in-a-row lines wins. Completing it unlocks
  the next level, up to level 10.
- **Full board:** all nine tiles must be matched. It is offered after the level
  has been completed in Classic.
- **Score:** `100 - 10 × wrong answers - 5 × hints`, limited to 0–100. The best
  score is kept per level and mode.
- The very first level 1 Classic round uses a fixed, guided order.

## Saving and recovery

```mermaid
flowchart TD
    Load["Read progress.json"] --> Exists{"File exists?"}
    Exists -- no --> Fresh["Start with new progress"]
    Exists -- yes --> Parse{"Valid and supported?"}
    Parse -- "corrupt" --> Quarantine["Keep a progress.json.corrupt-* copy, start fresh"]
    Parse -- "unsupported version or unreadable" --> Memory["Memory-only session with a warning"]
    Parse -- yes --> Round{"Saved round valid?"}
    Round -- no --> Drop["Discard the round, keep progress"]
    Round -- yes --> Resume["Offer to resume"]
```

- Saves are written to a temporary file and then moved over `progress.json`.
- The format is `schemaVersion` 1.
- Older saves without the welcome flag are treated as returning players.
- A save that had completed level 5 in the former five-level game unlocks level 6.

## Content rules

`QuestionLoader` rejects content unless there are exactly 90 questions (ten
levels of nine), IDs are unique, terms are unique within a level in each
language, and each item has English and French learning details with an HTTPS
source URL and a `yyyy-MM-dd` review date.
