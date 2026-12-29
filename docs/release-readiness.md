# Release readiness — draft

This is not a Store submission or an approved legal notice. The release identity,
publisher, support contact, public privacy-policy URL and final listing have not
been supplied. Do not publish until the open decisions and checks below are resolved.

## Observed package and verification

- The x64 Release app build passed with zero warnings and errors using
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true`.
  The latest Release test run passed: 46 passed, none failed or skipped, using
  `dotnet test tests\AIJargonBingo.Tests\AIJargonBingo.Tests.csproj --configuration Release`.
  The locally registered Release build previously loaded questions and prior
  progress, saved a hint, and restored its 95/100 score and hint after restart.
  These checks are not a clean-device installation test.
- An unsigned local x64 test bundle was produced at
  `src\AIJargonBingo.App\AppPackages\AIJargonBingo.App_1.0.0.0_Test\AIJargonBingo.App_1.0.0.0_x64.msixbundle`;
  it contains `AIJargonBingo.App_1.0.0.0_x64.msix`. The package build used
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=false`.
  The issue #5 rebuild succeeded with zero errors; packaging warned that
  `mspdbcmf.exe` was not found and did not generate a symbols package.
  `SignTool verify /pa /v` returned `No signature found` (exit code 1). The
  generated MSIX still has the placeholder publisher `CN=AppPublisher`; this
  ignored build output is not a signed Store upload.
- The package manifest declares x64, Windows Desktop and Universal minimum
  `10.0.17763.0`, `Microsoft.WindowsAppRuntime.2` minimum `2.7.2.0`,
  English and French resources, and the `runFullTrust` capability. The unused
  `systemAIModels` capability was removed: no app-level Windows AI/ML or
  generated-model API use was found in the reviewed app, core, or test source.
  The application entry point is full trust. Confirm actual OS and dependency
  support on clean machines; declared minimums are not evidence of successful
  installation.
- `dotnet list src\AIJargonBingo.App\AIJargonBingo.App.csproj package --include-transitive`
  shows the resolved `Microsoft.WindowsAppSDK` 2.7.2 graph includes
  `Microsoft.WindowsAppSDK.AI`, `.ML`, `.Search`, `.Widgets`, and `.WinUI`.
  The `.WinUI` package declares `Microsoft.Web.WebView2` 1.0.3719.77 as a
  dependency; the `.ML` package declares `Microsoft.Windows.AI.MachineLearning`
  2.5.103 as a dependency. No app-level WebView or Windows AI/ML API use was
  found in the reviewed source. Inspection of the generated bundle's nested
  MSIX found `Microsoft.Web.WebView2.Core.winmd`, `Microsoft.Web.WebView2.Core.dll`,
  `WebView2Loader.dll`, and `Microsoft.Windows.AI.MachineLearning.dll`; it did
  not contain `msedgewebview2.exe`. Its generated manifest has the
  `Microsoft.WindowsAppRuntime.2` dependency at minimum `2.7.2.0` and only the
  `runFullTrust` capability. These package relationships establish why the
  dependencies are present in the resolved graph, but do not establish that
  app code invokes them, that the full browser runtime is bundled, or that a
  clean device has no WebView2 runtime.
  **The transitive WebView2 and Windows AI/ML components remain unresolved
  against the brief's no-WebView/browser-runtime and no-live-AI requirements.**
  They were not stripped from the Windows App SDK package: no supported,
  behavior-preserving exclusion was established, and package metadata alone
  cannot demonstrate that removing them would preserve WinUI behavior.
- The manifest still contains template identity and display values, including
  `CN=AppPublisher`. These are not verified publisher credentials. The Store
  product ID is unconfigured; shared text contains no Store URL.

## Release blockers and decisions

1. Provide the actual reserved Store identity, matching publisher, display name,
   version and support contact. Do not use the template values as production identity.
2. Publish and verify the actual privacy policy at a stable public URL; it is
   **not published for now**. Supply the real URL to the Store. The app currently
   links to a localized in-app notice, not a published policy.
3. The unused `systemAIModels` capability has been removed. Before release,
   resolve whether the product restrictions prohibit the transitive WebView2
   and Windows AI/ML package components themselves or their use at runtime.
   The current package graph proves the dependency edges, not runtime use,
   clean-device behavior, or a supported way to remove the packages without
   affecting WinUI. Re-test any approved dependency/configuration change.
4. Review the template icons and assets, replace any that are not appropriate
   original release assets, and check trademarks and the product name.
5. Determine the Store account, markets, category, ratings and IARC responses
   based on the actual product. Complete identity, legal and policy reviews.
6. Resolve the missing symbols-package prerequisite if symbols are required.
   The build reported a missing `mspdbcmf.exe`; identify the appropriate
   installed Visual Studio/Windows SDK component before changing the setup.
7. Obtain a real listing and verify its product ID before configuring a Store
   link. A syntactically valid synthetic ID was used only in automated tests.

## Remaining real-device and distribution checks

- Issue #4 integration checks on Windows x64 build 26300 used the x64 Release
  app with a separate development package identity, a 150% display scale and
  an approximately 2880-by-1541 physical-pixel app window. UI Automation drove
  Classic to completion on all five levels: level 1 in English and levels 2–5
  in French. It also completed level 1 Full Board in English and level 2 Full
  Board in French. The automation selected answers using the bundled question
  content; this was not a human content review or a clean-device test.
- On the native level 1 Classic board, one hint and one wrong answer reduced
  the score from 100 to 85. Closing and reopening restored the hint, wrong-answer
  feedback and score; after retry, the wrong tile remained disabled for that
  clue. Completing the round showed 85/100. A native level 5 Classic replay
  reached 0/100 after ten wrong answers and finished; Progress still showed its
  earlier 100/100 Classic best. Other duplicate-input and all eight Classic win
  lines are covered by automated rule tests, not eight native playthroughs.
- On that same 150% configuration, native copy and PNG save were exercised in
  both languages and both modes. The copied text included the mode, score,
  hints and board, and each exported PNG was inspected and measured 1200×630.
  Cancelling the native image picker displayed the cancellation message. Other
  DPI settings remain unverified.
- LinkedIn and X were each selected, and the app reported that the browser
  opened during those checks; separate launch responses were not confirmed.
  The application uses fixed HTTPS destinations without result data or query
  strings, as also covered by tests. Destination pages and any service-side
  behavior were not inspected, so this is not confirmation of successful page
  loading or a complete external-sharing test; no post was submitted.
- With the app closed, malformed JSON was placed in the separate test identity's
  save location. The native app preserved it as a corrupt file and displayed a
  recovery dialog. Separately, an exclusive file lock on that identity's
  progress file caused a native save warning; this is not an ACL-denial test.
  The original French warning included an English system error. After the fix,
  repeating the locked-file check in the native French UI showed a localized
  warning and diagnostic code `0x80070005`, without the system message or path.
  English and French warning formatting is covered by automated tests.
  The test progress was backed up and restored after these checks. ACL-denied
  saves, denied clipboard access, offline gameplay/sharing, failed browser
  launch and other DPI settings remain unverified.
- The Release test command
  `dotnet test tests\AIJargonBingo.Tests\AIJargonBingo.Tests.csproj --configuration Release`
  passed 46 tests with none failed or skipped. The added save/reload integration
  test completes both modes sequentially on every level, checking unlocks,
  scores and persisted progress. The Release build command
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true`
  succeeded with zero warnings and errors.
- Issue #3 validation on Windows 11 Pro x64 build 26300, at 150% display
  scaling, used a separate development package identity and the native UI.
  At an approximately 1575-by-1350 physical-pixel window, Play previously
  clipped the rightmost level card after resizing. Binding the content width to
  the scroll viewport corrected that reproduction; Play was visually rechecked
  at approximately 1575-by-1350 and 1050-by-1200 physical pixels. At the
  narrower size, French Play and board and English results and share were also
  visually inspected; English glossary search and settings were inspected via
  UI Automation. This is not exhaustive resize or text-scaling coverage.
- English and French navigation, board, results, share, glossary, progress and
  settings were inspected in the native UI across two level 1 Classic rounds.
  Switching English to French while an answer was
  pending retained that answer and score; switching French to English on a new
  round retained its clue, board and score. This is not a review of every
  string or content entry. Tab focus was checked from the board's back button
  through the clue, hint and tiles, and one answer was submitted by keyboard;
  feedback and the next clue received focus. UI Automation exposed localized
  control names, but this does not verify Narrator speech or a complete
  keyboard-only journey.
- The fixed x64 Release build passed with zero warnings and errors using
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true`;
  `dotnet test tests\AIJargonBingo.Tests\AIJargonBingo.Tests.csproj --configuration Release`
  passed 41 tests with no failures or skips.
- Physical touchscreen testing and Narrator speech were not performed; a
  synthetic touch attempt failed without diagnostic output. System contrast,
  200% Windows text size and reduced-motion configurations were not changed on
  the shared machine, and no isolated configuration was identified for these
  checks. The human review of all 45 bilingual entries remains outstanding.
- **Not verified for issue #5:** The host reported Windows 10 Pro, build 26300,
  x64. The generated bundle is unsigned and uses the placeholder publisher
  above; no package installation was attempted. VM enumeration with `Get-VM`
  failed for lack of permission, so an isolated test VM could not be confirmed
  or used. Windows App Runtime 2.7.2 is installed for the current user, which
  does not establish dependency availability on a clean device. Signed
  installation, first launch, offline play, language resources, save/resume,
  update, uninstall, dependency acquisition and the actual minimum supported
  Windows version remain unverified.
- Windows App Certification Kit command-line and UI tools are installed in the
  Windows SDK, but WACK was not run: the available package is unsigned and no
  isolated test environment was accessible. Run WACK on the final signed
  package in an authorized test environment, inspect its final identity,
  capabilities and dependencies, and resolve any failures. Verify Store
  package/signing requirements through the authorized release workflow.
- Complete the remaining native combinations and Classic win lines on real
  devices; the rule and save tests and representative native playthroughs above
  do not replace that coverage. Check French expansion.
- Check keyboard-only play and focus, Narrator announcements, touch, high
  contrast, 200% Windows text size, window resizing and reduced-motion behavior
  on real configurations.
- In an isolated environment, test offline gameplay and sharing, denied
  clipboard access, ACL-denied saves and failed browser launch. Confirm actual
  destination-page behavior and that sharing occurs only on request.
- Repeat copy and exported 1200×630 PNG checks at other DPI settings.
- Validate all 45 bilingual content entries, examples and named references with
  a human reviewer. After all remaining issues and assets are finished, capture
  a final screenshot folder covering a representative tour of Play and level
  selection, gameplay through one complete level, wrong-answer and hint
  feedback, results, sharing, glossary, progress and settings; include
  representative English/French and Classic/Full Board views.

## Draft listing copy

### English

Learn AI vocabulary one clue at a time. Match terms in a row, column or diagonal,
then try the full board. Explore five levels with 45 examples covering AI basics,
tools, prompts, checking answers and agents. Review explanations, search the
glossary and optionally copy or save a scorecard. Play in English or French
without an in-game account. External sites need internet access and may require
sign-in. Confirm offline behavior on a clean device before publishing.

### Français

Découvre le vocabulaire de l’IA, un indice à la fois. Aligne des termes en
ligne, en colonne ou en diagonale, puis essaie la grille complète. Explore cinq
niveaux et 45 exemples sur les bases de l’IA, les outils, les prompts, la
vérification des réponses et les agents. Consulte les explications et le
lexique, puis copie ou enregistre ton score si tu le souhaites. Joue en français
ou en anglais sans compte dans le jeu. Les sites externes nécessitent Internet et
peuvent demander une connexion. Vérifier le fonctionnement hors ligne sur un
appareil vierge avant publication.

## Draft certification notes

- Start on Play. On a clean first launch, start level 1 in Classic and match
  Data, Model and Prompt, selecting the next action after each explanation and
  See results after the third. The guided order applies to the first level 1
  Classic round only.
- To test sharing, choose Share result. Copy and save are optional; LinkedIn and
  X open only when selected. The player supplies any pasted text or attachment.
- Switch language and theme in Settings; Reset progress asks for confirmation.
  There is no in-game account or purchase flow in the reviewed app code.
- The manifest declares `runFullTrust`; the unused `systemAIModels` capability
  was removed. The transitive WebView2 and Windows AI/ML package components
  remain an unresolved product-restriction review item. The current package is
  unsigned, uses placeholder identity values and has not passed Store
  certification.

## Draft privacy text — review before publication

- **Publisher:** [actual publisher]
- **Contact:** [working support contact]
- **Effective date:** [actual date]
- **Public policy URL:** [not yet published]

AI Jargon Bingo stores game settings, unlocked levels, best scores, encountered
term IDs and the current round in a `progress.json` file in the Windows app
profile. The app uses that information to restore play and show progress. Its
reviewed gameplay and sharing code does not send game scores to a developer
server and does not ask for an in-game account. Review the final package and
third-party dependencies before making broader claims about all data processing.

Reset progress replaces the active progress with a fresh state. A malformed
save can be retained separately for recovery, and temporary files may remain
after an interrupted or failed write; Reset does not explicitly remove these.
Windows backup, synchronization, retention and uninstall behavior depend on the
device and settings and must be verified for the final package.

Sharing is voluntary. Copy places the result on the Windows clipboard, where
the user's clipboard history or synchronization settings may apply. A saved PNG
remains at the location the user selects until removed. LinkedIn and X are
opened externally only when selected; the user decides whether to paste or post,
and those services have their own policies. Microsoft Store services have
their own terms and privacy practices.

[Review applicable retention, security, access and deletion rights, external
services, publisher details, contact method and local legal requirements.
Publish the reviewed policy at the real stable URL before Store submission.]
