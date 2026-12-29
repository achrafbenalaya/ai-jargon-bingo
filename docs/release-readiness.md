# Release readiness — draft

This is not a Store submission or an approved legal notice. The release identity,
publisher, support contact, public privacy-policy URL and final listing have not
been supplied. Do not publish until the open decisions and checks below are resolved.

## Observed package and verification

- The x64 Release app build passed with zero warnings and errors using
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true`.
  Release tests passed: 41 passed, none failed or skipped, using
  `dotnet test tests\AIJargonBingo.Tests\AIJargonBingo.Tests.csproj --configuration Release`.
  The locally registered Release build previously loaded questions and prior
  progress, saved a hint, and restored its 95/100 score and hint after restart.
  These checks are not a clean-device installation test.
- An unsigned local x64 test bundle was produced at
  `src\AIJargonBingo.App\AppPackages\AIJargonBingo.App_1.0.0.0_Test\AIJargonBingo.App_1.0.0.0_x64.msixbundle`;
  it contains `AIJargonBingo.App_1.0.0.0_x64.msix`. The package build used
  `dotnet build src\AIJargonBingo.App\AIJargonBingo.App.csproj --configuration Release -p:Platform=x64 -r win-x64 -p:SelfContained=true -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=false`.
  It succeeded with no errors; packaging warned that `mspdbcmf.exe` was not
  found and did not generate a symbols package. This ignored build output is
  not a signed Store upload.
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

1. Provide the actual reserved Store identity, matching publisher, display name,
   version and support contact. Do not use the template values as production identity.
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

- On a clean x64 Windows PC or VM without the development environment, install a
  properly signed test package and required Windows App Runtime; verify first
  launch, offline play, language resources, save/resume, update and uninstall.
  Repeat on the actual minimum supported Windows version and other architectures
  only if they will be supported. The unsigned local MSIX is not that test.
- Run Windows App Certification Kit on the final package, inspect its final
  identity, capabilities and dependencies, and resolve failures. Verify Store
  package/signing requirements through the authorized release workflow.
- Complete every level, all Classic win lines, Full Board, zero score, replay and
  best-score preservation. Check both languages and French expansion.
- Check keyboard-only play and focus, Narrator announcements, touch, high
  contrast, 200% Windows text size, window resizing and reduced-motion behavior
  on real configurations.
- In a controlled environment, test offline gameplay and sharing, denied
  clipboard access, unwritable and corrupt saves, canceled image picker, and
  failed browser launch. Confirm LinkedIn and X open only on request, contain no
  result in the URL, and never post automatically. Clipboard-denied and network
  errors have so far only been simulated; external launches were not exercised.
- Verify copy and exported 1200×630 PNG in both languages and modes, and inspect
  the image at different DPI settings. A local 150%-scale test produced and
  visually checked English Classic and French Full Board cards.
- Validate all 45 bilingual content entries, examples and named references with
  a human reviewer. Capture original screenshots of the final application.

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
  was removed. The app now uses WinUI and Runtime component packages rather
  than the full metapackage, removing the Windows AI/ML packages and binaries.
  WinUI's WebView2 SDK interop/loader remains, but no browser executable,
  WebView control, or browser process use is present. The package is unsigned,
  uses placeholder identity values and has not passed Store certification.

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
