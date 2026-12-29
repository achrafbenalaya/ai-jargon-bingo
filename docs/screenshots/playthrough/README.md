# Native app screenshot tour

These are unedited PNG window captures of the native WinUI app, not HTML
mockups or generated UI. Open a numbered image at full size for readable text.

This tour shows the earlier five-level design. See
[current screenshots](../current/README.md) for the present interface.

## Capture conditions

- App source: `1c464e9ad200004314e0bcafad8dc7dc19e0ebd3` (main, including
  the original release icon from PR #18).
- Windows x64 build 26300; Release, self-contained `win-x64` build.
- 150% display scaling (144 DPI); app window 2880 x 1541 physical pixels.
  The native capture excludes the invisible window margin: each PNG is
  2862 x 1532 pixels. No resizing, retouching or compositing was applied.
- A new checkout-specific development package identity was used via
  `winapp run --unique-identity`. No existing user's progress was reset,
  copied, edited or deleted. The app code and bundled content were unchanged.
- English (`en-US`), Classic, level 1, dark appearance inherited from System
  for the complete playthrough; French (`fr-FR`) and explicit Light theme
  for the later representative screens.

## Actual play sequence

The app's built-in first-run guided round placed Data, Model and Prompt in the
first row and presented their clues in that order. On clue 1, Show hint reduced
100 to 95. Choosing Token deliberately was wrong and reduced 95 to 85. Try again,
then Data, Model and Prompt completed the row. Each correct-answer explanation
and the next-clue state is captured. See results finished the round at **85/100**,
with **one hint**, **one wrong answer**, and **three matched terms**.
Level 2 was unlocked. No saved-round order or score was injected.

## Ordered index

| Image | State / action |
|---|---|
| [01](01-startup-level-selection.png) | Fresh startup and level selection; new icon in the title bar; only level 1 unlocked. |
| [02](02-classic-clue-1.png) | First Classic clue, Data; score 100/100. |
| [03](03-clue-1-hint.png) | Hint displayed; score 95/100. |
| [04](04-clue-1-wrong-answer.png) | Token selected incorrectly; explanation and Try again; score 85/100. |
| [05](05-clue-1-retry.png) | Retry state; Token remains disabled for this clue. |
| [06](06-clue-1-correct-data.png) | Data matched; correct-answer explanation; one match. |
| [07](07-classic-clue-2.png) | Second clue, Model. |
| [08](08-clue-2-correct-model.png) | Model matched; correct-answer explanation; two matches. |
| [09](09-classic-clue-3.png) | Third clue, Prompt. |
| [10](10-clue-3-correct-prompt-bingo.png) | Prompt matched; first-row bingo and See results. |
| [11](11-classic-results-85.png) | Completed level, 85/100, one hint, and the three learned terms. |
| [12](12-sharing-preview.png) | Share result: scorecard preview and sharing instructions, at top of page. |
| [13](13-sharing-actions.png) | Same share page scrolled down: result text, Copy, Save PNG, LinkedIn and X controls. |
| [14](14-glossary.png) | English glossary, unfiltered, top of scrollable list. |
| [15](15-glossary-search-data.png) | English glossary filtered by `Data`; matches include example text. |
| [16](16-progress.png) | Progress: three of 45 terms encountered, level 1 Classic best 85/100. |
| [17](17-settings-english.png) | English settings; System theme is displayed dark. |
| [18](18-settings-french-dark.png) | Language changed to French; System theme still dark. |
| [19](19-settings-french-light.png) | French settings after selecting Light. |
| [20](20-level-selection-french-light.png) | French level selection, level 2 unlocked, level 1 best 85/100. |
| [21](21-glossary-french-light.png) | French glossary filtered by `Données`. |
| [22](22-progress-french-light.png) | French progress in Light theme; same completed Classic round. |

## Capture method and boundaries

Launch from the repository root with the installed WinApp CLI:

```powershell
winapp run src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p Platform=x64 -p RuntimeIdentifier=win-x64 -p SelfContained=true --unique-identity --devtools off --detach --json
winapp ui inspect -a <returned-PID> --interactive
winapp ui screenshot -w <app-window-handle> --focus -o <numbered-image.png> --json
```

The CLI bundled in the restored `Microsoft.Windows.SDK.BuildTools.WinApp`
0.9.0 package was used because `winapp` was not on PATH. UI Automation invoked
native controls; screenshots captured the app window only. Sharing spans two
images because its content exceeds the window height.

This is the selected representative tour plus one complete Classic level,
not an exhaustive walkthrough of all five levels or Full Board mode. No French
gameplay round, Full Board round, privacy/reset dialog, file picker, exported
scorecard, clipboard operation, external website, or Store installation is
captured. Sharing controls are shown but were not activated to copy, save,
open a site or publish anything. The launch build passed with zero warnings
and errors. Every PNG was decoded, dimension-checked and visually inspected.

These captures are not Store publication, trademark/name clearance, privacy
approval, or proof of clean-device compatibility. Those release decisions remain
separate, including the owner inputs tracked in issue #7 and issue #8.
