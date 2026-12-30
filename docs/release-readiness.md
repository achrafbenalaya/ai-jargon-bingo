# Release readiness — draft

This is not a Store submission or an approved legal notice. The Partner Center
identity has been supplied and applied; the support contact, public privacy-policy
URL and final listing have not. Do not publish until the open decisions and checks
below are resolved.

## Partner Center identity

- Package name: `19050AchrafBenAlaya.ai-jargon-bingo`
- Publisher: `CN=FAC4C606-EAA8-4EE8-90EF-8BE1E2BE57B8`
- Publisher display name: `Achraf Ben Alaya`
- Store ID: `9N4FMWR69W68`; no Store link is enabled before the listing is live
  and verified.
- Package version: `1.0.0.0`; its availability in Partner Center has not been
  checked.

This identity differs from the previous development package. Windows keeps its
local data in a separate app profile: the older profile is not overwritten, but
its saves are not automatically migrated to the new identity.

## Current version: ten levels

The app now has ten levels (90 English/French questions with offline learning
cards), a first-run Welcome screen with a practice tile, and redesigned screens.
See the [architecture overview](architecture.md).

- The self-contained x64 Release build passes, and the Release test run passed
  75 tests with none failed or skipped.
- No qualified human factual or French review has been performed. Twelve primary
  sources were checked for the 45 questions added in levels 6–10.
- Narrator, high contrast, reduced motion, 200% text size, touch, disconnected
  offline use and clean-device installation have not been verified for this
  version.

The package, integration and device records below were made for the earlier
five-level version (45 questions, 41 or 48 tests). They are kept as history and
do not verify the current one.

## Observed package and verification

- The x64 Release app build passed with zero warnings and errors using
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true`.
  The latest Release test run passed: 48 passed, none failed or skipped, using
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
- The full `Microsoft.WindowsAppSDK` 2.7.2 metapackage was replaced with the
  supported component packages `Microsoft.WindowsAppSDK.WinUI` 2.7.2 and
  `Microsoft.WindowsAppSDK.Runtime` 2.7.2. Microsoft documents both the
  main package and individual sub-packages as supported consumption options.
  This preserves WinUI 3, removes the resolved AI/ML and unrelated component
  packages, and produced a successful Release build and 41 passing tests.
- The component package graph now contains only `Microsoft.Web.WebView2`
  1.0.3719.77 in addition to the WinUI/runtime support packages. Its package
  nuspec declares WebView2 and Microsoft Learn documents the WinUI 3
  `WebView2` control as a wrapper around the separate WebView2 SDK/runtime.
  The generated nested MSIX contains only `Microsoft.Web.WebView2.Core.winmd`,
  `Microsoft.Web.WebView2.Core.dll`, and `WebView2Loader.dll`; it contains no
  `Microsoft.Windows.AI.MachineLearning.dll`, ONNX Runtime/DirectML binary,
  or `msedgewebview2.exe`. No app-level WebView, WebView2, Windows AI/ML,
  model, or live-generation API call was found in the source or tests.
- **Disposition:** the WinUI 3 package still brings WebView2 SDK interop/loader
  files, but those files are not evidence of browser-runtime use. Microsoft
  defines runtime use as constructing/initializing the `WebView2` control and
  requires the separate Evergreen or fixed WebView2 runtime for that use.
  Since the app has no WebView control/API call and the package contains no
  Chromium browser executable, this app does not invoke or bundle the browser
  runtime. Switching frameworks is unnecessary. The live-AI risk is resolved:
  the package change removes Windows AI/ML components rather than assuming
  their presence is inert.
- The manifest still contains template identity and display values, including
  `CN=AppPublisher`. These are not verified publisher credentials. The Store
  product ID is unconfigured; shared text contains no Store URL.

## Release blockers and decisions

1. Verify the supplied Store identity and version in Partner Center, and provide
   the support contact. Sign and validate the final package before distribution.
2. Publish and verify the actual privacy policy at a stable public URL; it is
   **not published for now**. Supply the real URL to the Store. The app currently
   links to a localized in-app notice, not a published policy.
3. The unused `systemAIModels` capability and the full Windows App SDK
   metapackage are removed. The app now references WinUI and Runtime component
   packages only; AI/ML packages and binaries are absent from the package.
   WebView2 interop/loader files remain as a transitive WinUI SDK dependency,
   but Microsoft documents the browser runtime separately and no app/WebView
   process use is present. No vendor-policy waiver or clean-device browser
   process check is needed to distinguish SDK interop from runtime use, but
   the remaining clean-device release test must verify that first launch and
   normal gameplay start no browser or AI process and produce no live-AI call.
   If the written brief bans even transitive SDK interop files rather than
   browser runtime or usage, only the author of that brief can decide it.
4. Newly generated app-icon artwork now replaces the crossed-box placeholders
   across the desktop icon, package logos and splash/tile artwork; its 1024px
   source is `src\AIJargonBingo.App\Assets\AppIcon.Source.png`. This does not
   clear product-name or trademark rights; obtain the authorized owner's
   approval before publishing.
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
  Board in French. On the revisit, it completed both Classic and Full Board on
  all five levels in English, with nine matches in each Full Board round. The
  automation selected answers using the bundled question content; this was not
  a human content review or a clean-device test.
- On the native level 1 Classic board, one hint and one wrong answer reduced
  the score from 100 to 85. Closing and reopening restored the hint, wrong-answer
  feedback and score; after retry, the wrong tile remained disabled for that
  clue. Completing the round showed 85/100. A native level 5 Classic replay
  reached 0/100 after ten wrong answers and finished; Progress still showed its
  earlier 100/100 Classic best. Other duplicate-input behavior is covered by
  automated rule tests. On the revisit, all eight Classic win lines were also
  exercised through the native UI on level 1 using deliberately controlled
  saved-round clue orders; these were not naturally randomized playthroughs.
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
  passed 48 tests with none failed or skipped. The save/reload integration
  test completes both modes sequentially on every level, checking unlocks,
  scores and persisted progress. Two additional tests use exclusively locked
  files in a temporary directory to check unavailable reads, preserved saves
  after a blocked write, and a successful retry. These are file-sharing failures,
  not ACL-denial tests. Existing share-action tests inject exceptions and
  unsuccessful returns into the action wrapper; they do not exercise denied
  clipboard access or a failed browser launch through the native UI. The
  Release build command
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true`
  succeeded with zero warnings and errors.
- During the issue #4 revisit, all three connected monitors reported 144 DPI
  (150% scaling); no other DPI was available without changing shared settings.
  Windows Sandbox was not present and VM enumeration was denied, so no isolated
  Windows environment was available for the remaining OS-integration checks.
  Complete those checks on an isolated Windows VM or test machine with
  controllable permissions, networking, browser and display scaling.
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
- In the issue #3 follow-up on the same Windows build and 150% scaling,
  starting or resuming a round could return focus to the title bar. After the
  fix, UI Automation confirmed focus on the clue for a new round and a resumed
  unanswered round, and on the feedback for a resumed explained answer.
  French board, glossary search, progress, settings, results and sharing were
  inspected at approximately 700-by-800 physical pixels; navigation overflow
  exposed the localized settings item. This is representative, not exhaustive
  French expansion or keyboard-only coverage. A further keyboard traversal
  attempt was blocked because the app was not foreground.
- UI Automation live-region events were observed for an English hint, correct
  feedback and score, and a French next clue, incorrect feedback and score.
  Localized control names were also exposed. Events do not establish that Narrator
  spoke them or that their timing is usable with a screen reader.
- All 45 English/French entries were read for cross-language consistency, and
  each term, clue, hint and explanation was checked for nonempty content. The
  resource files had matching keys. The French transcription and quiz-answer
  explanations were aligned with English, and an English plan explanation was
  corrected grammatically. This does not replace a qualified human translation,
  example or reference review.
- The follow-up build
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true --no-restore`
  passed with zero warnings and errors; the focused content test command
  `dotnet test tests\AIJargonBingo.Tests\AIJargonBingo.Tests.csproj --configuration Release --filter FullyQualifiedName~ContentTests --no-restore`
  passed 6 tests.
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
  do not replace that coverage. Check French expansion across configurations.
- Check keyboard-only play and focus, Narrator announcements, touch, high
  contrast, 200% Windows text size, window resizing and reduced-motion behavior
  on real configurations.
- In an isolated environment, test offline gameplay and sharing, denied
  clipboard access, ACL-denied saves and failed browser launch. Confirm actual
  destination-page behavior and that sharing occurs only on request.
- Repeat copy and exported 1200×630 PNG checks at other DPI settings.
- Validate all 90 bilingual content entries, examples and named references with
  a human reviewer. The [native screenshot tour](screenshots/playthrough/README.md)
  records the merged release-icon build, a complete English level 1 Classic
  round at 85/100 (one hint and one wrong answer), sharing previews, glossary,
  progress, settings and representative French/Light views. It does not include
  Full Board gameplay or a French gameplay round; see its index for exact
  capture conditions and omissions.

## Draft listing copy

### English

Learn AI vocabulary, one clue at a time. Match terms in a row, column or diagonal
to score a bingo, then take on the full board. Explore ten levels with 90
examples covering AI basics, tools, prompts, checking answers, agents, language
models, sourced answers, privacy and evaluation. Read explanations, open
offline Learn more cards, search the glossary, and optionally copy or save a
scorecard. Play
in English or French, with no in-game account. External links open only when
selected and may require an internet connection or account.

### Français

Découvre le vocabulaire de l’IA, un indice à la fois. Aligne des termes sur une
ligne, une colonne ou une diagonale pour faire un bingo, puis relève le défi de
la grille complète. Explore dix niveaux et 90 exemples sur les bases de l’IA,
les outils, les prompts, la vérification des réponses, les agents, les modèles
de langage, les réponses sourcées, la confidentialité et l’évaluation. Lis les
explications, ouvre les fiches « En savoir plus » hors ligne, cherche dans le
glossaire et, si tu le souhaites, copie ou enregistre ta carte de score. Joue en français ou en anglais, sans compte dans
le jeu. Les liens externes ne s’ouvrent que si tu les sélectionnes et peuvent
nécessiter une connexion Internet ou un compte.

## Draft certification notes

- A clean first launch opens the Welcome screen. Start level 1 in Classic and
  match Data, Model and Prompt, selecting the next action after each explanation and
  See results after the third. The guided order applies to the first level 1
  Classic round only.
- To test sharing, choose Share result. Copy and save are optional; LinkedIn and
  X open only when selected. The player supplies any pasted text or attachment.
- Switch language and theme in Settings; Reset progress asks for confirmation.
  There is no in-game account or purchase flow in the reviewed app code.
- The manifest declares `runFullTrust`; the unused `systemAIModels` capability
  was removed. The app now uses WinUI and Runtime component packages rather
  than the full metapackage, removing the Windows AI/ML packages and binaries.
  WinUI's WebView2 SDK interop/loader remains, but no browser executable,
  WebView control, or browser process use is present. The package is unsigned
  and has not passed Store certification.

## Draft privacy text — review before publication

- **Publisher:** [actual publisher]
- **Contact:** [working support contact]
- **Effective date:** [actual date]
- **Public policy URL:** [not yet published]

AI Jargon Bingo stores game settings, unlocked levels, best scores, encountered
term IDs, whether the Welcome screen was dismissed and the current round in a `progress.json` file in the Windows app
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
