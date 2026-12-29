using AIJargonBingo.Core;
using AIJargonBingo_App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.ApplicationModel;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.System;
using Microsoft.Windows.ApplicationModel.Resources;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;

namespace AIJargonBingo_App;

public sealed partial class MainPage : Page
{
    private readonly ResourceManager _resources = new();
    private readonly ResourceContext _resourceContext;
    private QuestionCatalog? _catalog;
    private GameEngine? _engine;
    private LocalProgressStore? _store;
    private bool _saveEnabled = true;
    private bool _updatingSettings;
    private int _featuredLevel = 1;
    private readonly List<Button> _tileButtons = [];
    private readonly FeedbackSoundPlayer _feedbackSounds = new();

    public MainPage()
    {
        _resourceContext = _resources.CreateResourceContext();
        _resourceContext.QualifierValues["Language"] = "en-US";
        InitializeComponent();
        Loaded += MainPage_Loaded;
    }

    private string T(string key) => _resources.MainResourceMap.GetValue($"Resources/{key}", _resourceContext).ValueAsString;
    private string F(string key, params object[] args) => string.Format(T(key), args);
    private GameLanguage ContentLanguage => _engine?.Progress.Language == "fr-FR" ? GameLanguage.French : GameLanguage.English;
    private string LevelName(int level) => T($"Level{level}");
    private string ModeName(GameMode mode) => T(mode == GameMode.Classic ? "Classic" : "FullBoard");

    private async void MainPage_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= MainPage_Loaded;
        Navigation.SelectedItem = Navigation.MenuItems[0];
        await LoadQuestionsAsync();
    }

    private async Task LoadQuestionsAsync()
    {
        try
        {
            var path = Path.Combine(Package.Current.InstalledLocation.Path, "Assets", "Content", "questions.json");
            _catalog = QuestionLoader.Load(File.ReadAllText(path));
            _store = new LocalProgressStore(ApplicationData.Current.LocalFolder.Path);
            var result = await _store.LoadAsync(_catalog);
            _engine = new GameEngine(_catalog, result.Progress);
            _saveEnabled = result.Status is not (ProgressLoadStatus.Unavailable or ProgressLoadStatus.UnsupportedVersion);
            ApplyLanguage();
            ApplyTheme();
            if (result.Status == ProgressLoadStatus.Corrupt)
            {
                var dialog = new ContentDialog
                {
                    XamlRoot = XamlRoot,
                    Title = T("CorruptTitle"),
                    Content = T("CorruptMessage"),
                    PrimaryButtonText = T("StartFresh"),
                    CloseButtonText = T("Cancel"),
                    DefaultButton = ContentDialogButton.Close
                };
                _saveEnabled = await dialog.ShowAsync() == ContentDialogResult.Primary;
                if (!_saveEnabled) SetWarning(T("MemoryOnly"));
            }
            else if (result.Status == ProgressLoadStatus.InvalidRound)
            {
                SetWarning(T("RecoveredRound"));
                await SaveAsync();
            }
            else if (!_saveEnabled) SetWarning(T("MemoryOnly"));
            ShowPlay();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            ShowPanel(ErrorPanel);
            ErrorText.Text = exception.Message;
        }
    }

    private async void Retry_Click(object sender, RoutedEventArgs e) => await LoadQuestionsAsync();

    private async Task SaveAsync()
    {
        if (!_saveEnabled || _store is null || _engine is null) return;
        try
        {
            await _store.SaveAsync(_engine.Progress);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SetWarning(SaveWarning.Format(T("SaveWarning"), T("SaveErrorCode"), exception));
        }
    }

    private void SetWarning(string text)
    {
        StorageWarning.Text = text;
        StorageWarning.Visibility = Visibility.Visible;
        Announce(StorageWarning);
    }

    private void ShowPanel(UIElement panel)
    {
        LoadingPanel.Visibility = Visibility.Collapsed;
        ErrorPanel.Visibility = Visibility.Collapsed;
        PlayPanel.Visibility = Visibility.Collapsed;
        BoardPanel.Visibility = Visibility.Collapsed;
        ResultsPanel.Visibility = Visibility.Collapsed;
        SharePanel.Visibility = Visibility.Collapsed;
        GlossaryPanel.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Collapsed;
        SettingsPanel.Visibility = Visibility.Collapsed;
        panel.Visibility = Visibility.Visible;
    }

    private void ShowPlay()
    {
        if (_engine is null) return;
        var progress = _engine.Progress;
        _featuredLevel = progress.ActiveRound is { Phase: not RoundPhase.Complete } active
            ? active.Level
            : Enumerable.Range(1, QuestionCatalog.LevelCount)
                .FirstOrDefault(level => !progress.ClassicCompletedLevels.Contains(level), QuestionCatalog.LevelCount);
        FeaturedHeading.Text = progress.ActiveRound is { Phase: not RoundPhase.Complete }
            ? T("CurrentFeatured") : T("NextFeatured");
        FeaturedTitle.Text = F("LevelTitle", _featuredLevel, LevelName(_featuredLevel));
        FeaturedDescription.Text = T($"Description{_featuredLevel}");
        FeaturedStatus.Text = BestScoreText(_featuredLevel);
        FeaturedButton.Content = F("StartLevel", _featuredLevel);
        FeaturedButton.IsEnabled = _featuredLevel <= progress.HighestUnlockedLevel;
        ContinueButton.Visibility = progress.ActiveRound is { Phase: not RoundPhase.Complete }
            ? Visibility.Visible : Visibility.Collapsed;
        LevelCards.Children.Clear();

        foreach (var level in Enumerable.Range(1, QuestionCatalog.LevelCount).Where(level => level != _featuredLevel))
        {
            var unlocked = level <= progress.HighestUnlockedLevel;
            var content = new StackPanel { Spacing = 10 };
            content.Children.Add(new FontIcon
            {
                Glyph = ((char)(level switch
                {
                    1 => Symbol.Library,
                    2 => Symbol.Contact,
                    3 => Symbol.Message,
                    4 => Symbol.Important,
                    _ => Symbol.World
                })).ToString(),
                FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Segoe MDL2 Assets"),
                HorizontalAlignment = HorizontalAlignment.Left,
                FontSize = 32
            });
            content.Children.Add(new TextBlock
            {
                Text = F("LevelTitle", level, LevelName(level)),
                FontSize = 19,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            });
            content.Children.Add(new TextBlock
            {
                Text = unlocked ? BestScoreText(level) : $"🔒 {T("Locked")}",
                TextWrapping = TextWrapping.Wrap
            });
            var button = new Button
            {
                Content = content,
                Tag = level,
                IsEnabled = unlocked,
                MinHeight = 160,
                Padding = new Thickness(20),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Top,
                CornerRadius = new CornerRadius(12)
            };
            AutomationProperties.SetName(button, $"{F("LevelTitle", level, LevelName(level))}, {(unlocked ? BestScoreText(level) : T("Locked"))}");
            button.Click += Level_Click;
            LevelCards.Children.Add(button);
        }

        ArrangeLevelCards(LevelCards.ActualWidth);
        ShowPanel(PlayPanel);
    }

    private void HeroLayout_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var showArt = e.NewSize.Width >= 560;
        HeroArtColumn.Width = showArt ? new GridLength(2, GridUnitType.Star) : new GridLength(0);
        HeroArt.Visibility = showArt ? Visibility.Visible : Visibility.Collapsed;
    }

    private void LevelCards_SizeChanged(object sender, SizeChangedEventArgs e) => ArrangeLevelCards(e.NewSize.Width);

    private void ArrangeLevelCards(double width)
    {
        var columns = width >= 820 ? 4 : width >= 420 ? 2 : 1;
        LevelCards.ColumnDefinitions.Clear();
        LevelCards.RowDefinitions.Clear();
        for (var column = 0; column < columns; column++)
            LevelCards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var row = 0; row < (LevelCards.Children.Count + columns - 1) / columns; row++)
            LevelCards.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var index = 0; index < LevelCards.Children.Count; index++)
        {
            if (LevelCards.Children[index] is not FrameworkElement card) continue;
            Grid.SetRow(card, index / columns);
            Grid.SetColumn(card, index % columns);
        }
    }

    private string BestScoreText(int level)
    {
        var score = _engine!.Progress.GetBestScore(level, GameMode.Classic);
        return score is null ? T("NotCompleted") : F("BestClassic", score);
    }

    private async Task StartRoundAsync(int level, GameMode mode)
    {
        if (_engine is null) return;
        if (_engine.ActiveRound is { Phase: not RoundPhase.Complete })
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = T("ReplaceTitle"),
                Content = T("ReplaceMessage"),
                PrimaryButtonText = T("Replace"),
                CloseButtonText = T("KeepPlaying"),
                DefaultButton = ContentDialogButton.Close
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            _engine.AbandonActiveRound();
        }

        _engine.Start(level, mode);
        ShowBoard(focusClue: true);
        await SaveAsync();
    }

    private async void Featured_Click(object sender, RoutedEventArgs e) => await StartRoundAsync(_featuredLevel, GameMode.Classic);
    private async void Level_Click(object sender, RoutedEventArgs e) => await StartRoundAsync((int)((Button)sender).Tag, GameMode.Classic);
    private void Continue_Click(object sender, RoutedEventArgs e) => ShowBoard(focusClue: true);
    private void BackToPlay_Click(object sender, RoutedEventArgs e) => ShowPlay();
    private void Navigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (_engine is null || args.SelectedItem is not NavigationViewItem item) return;
        switch ((string)item.Tag)
        {
            case "Play": ShowPlay(); break;
            case "Glossary": ShowGlossary(); break;
            case "Progress": ShowProgress(); break;
            case "Settings": ShowSettings(); break;
        }
    }

    private void ShowBoard(bool focusClue = false)
    {
        if (_engine?.ActiveRound is not { } round || _catalog is null || _engine.CurrentClue is not { } clue) return;
        ShowPanel(BoardPanel);
        BoardMascot.Show(GameplayFeedbackMapping.ForRound(round));
        BoardTitle.Text = F("BoardTitle", round.Level, LevelName(round.Level), ModeName(round.Mode));
        BoardStats.Text = F("BoardStats", round.MatchedIds.Count, round.Score);
        BoardProgress.Value = round.MatchedIds.Count;
        BoardInstructions.Text = T(round.Mode == GameMode.FullBoard ? "FullBoardInstructions" : "ClassicInstructions");
        ClueNumber.Text = F("ClueNumber", round.CurrentClueIndex + 1);
        ClueText.Text = clue.GetText(ContentLanguage).Clue;
        HintText.Text = clue.GetText(ContentLanguage).Hint;
        HintText.Visibility = round.HintUsed ? Visibility.Visible : Visibility.Collapsed;
        HintButton.IsEnabled = round.Phase == RoundPhase.Asking && !round.HintUsed;
        FeedbackPanel.Visibility = round.Phase == RoundPhase.Explained ? Visibility.Visible : Visibility.Collapsed;

        if (round.Phase == RoundPhase.Explained && _engine.FeedbackQuestion is { } feedback)
        {
            FeedbackText.Text = $"{T(round.PendingIsCorrect == true ? "Correct" : "Incorrect")} {feedback.GetText(ContentLanguage).Explanation}";
            NextButton.Content = T(round.PendingIsCorrect == false ? "Retry" : _engine.IsWin() ? "Results" : "NextClue");
        }

        TileGrid.Children.Clear();
        _tileButtons.Clear();
        for (var index = 0; index < round.TileIds.Count; index++)
        {
            var id = round.TileIds[index];
            var term = _catalog.GetById(id).GetText(ContentLanguage).Term;
            var matched = round.MatchedIds.Contains(id);
            var wrong = round.WrongIdsThisClue.Contains(id);
            var status = T(matched ? "Matched" : wrong ? "WrongTile" : "Available");
            var label = new TextBlock
            {
                Text = $"{(matched ? "✓ " : wrong ? "↻ " : "")}{term}",
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                FontSize = 17,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
            };
            if (matched || wrong)
                label.Style = (Style)Application.Current.Resources[matched ? "MatchedTileText" : "WrongTileText"];
            var tileContent = new StackPanel
            {
                Spacing = 10,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center
            };
            tileContent.Children.Add(new FontIcon
            {
                Glyph = ((char)((index % 3) switch
                {
                    0 => Symbol.Library,
                    1 => Symbol.Message,
                    _ => Symbol.OutlineStar
                })).ToString(),
                FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = 26
            });
            tileContent.Children.Add(label);
            var tileBorder = new Border
            {
                Child = tileContent,
                Padding = new Thickness(8),
                CornerRadius = new CornerRadius(10),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            if (matched || wrong)
                tileBorder.Style = (Style)Application.Current.Resources[matched ? "MatchedTileContent" : "WrongTileContent"];
            var button = new Button
            {
                Content = tileBorder,
                Tag = id,
                MinHeight = 118,
                MinWidth = 44,
                Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                CornerRadius = new CornerRadius(12),
                IsEnabled = round.Phase == RoundPhase.Asking && !matched && !wrong
            };
            AutomationProperties.SetName(button, F("TileName", term, status, index / 3 + 1, index % 3 + 1));
            Grid.SetRow(button, index / 3);
            Grid.SetColumn(button, index % 3);
            button.Click += Tile_Click;
            TileGrid.Children.Add(button);
            _tileButtons.Add(button);
        }

        if (focusClue)
            (round.Phase == RoundPhase.Explained ? FeedbackText : ClueText).Focus(FocusState.Programmatic);
    }

    private async void Tile_Click(object sender, RoutedEventArgs e)
    {
        if (_engine is null) return;
        var outcome = _engine.Select((string)((Button)sender).Tag);
        if (outcome == SelectionOutcome.Ignored) return;
        _feedbackSounds.Play(GameplayFeedbackMapping.ForSelection(outcome), _engine.Progress.SoundEnabled);
        ShowBoard();
        FeedbackText.Focus(FocusState.Programmatic);
        Announce(FeedbackText);
        Announce(BoardStats);
        await SaveAsync();
    }

    private async void Hint_Click(object sender, RoutedEventArgs e)
    {
        if (_engine?.Hint() != true) return;
        ShowBoard();
        HintText.Focus(FocusState.Programmatic);
        Announce(HintText);
        Announce(BoardStats);
        await SaveAsync();
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        if (_engine is null) return;
        if (_engine.IsWin() && _engine.ActiveRound?.PendingIsCorrect == true)
        {
            if (_engine.SeeResults())
            {
                _feedbackSounds.Play(GameplayFeedbackMapping.ForRound(_engine.ActiveRound), _engine.Progress.SoundEnabled);
                ShowResults();
                await SaveAsync();
            }
        }
        else if (_engine.Next())
        {
            ShowBoard(focusClue: true);
            Announce(ClueText);
            await SaveAsync();
        }
    }

    private void ShowResults()
    {
        if (_engine?.ActiveRound is not { } round || _catalog is null) return;
        ResultsMascot.Show(GameplayFeedbackMapping.ForRound(round));
        ResultsSummary.Text = $"{LevelName(round.Level)} · {ModeName(round.Mode)} · {round.Score}/100";
        ResultLevel.Text = F("LevelTitle", round.Level, LevelName(round.Level)) + $" · {ModeName(round.Mode)}";
        ResultScore.Text = $"{round.Score}/100";
        ResultHints.Text = F("ShareHints", round.HintsUsed);
        ResultsTerms.Children.Clear();
        foreach (var id in round.MatchedIds)
        {
            var text = _catalog.GetById(id).GetText(ContentLanguage);
            ResultsTerms.Children.Add(new TextBlock
            {
                Text = $"✓ {text.Term} — {text.Explanation}",
                TextWrapping = TextWrapping.Wrap
            });
        }

        FullBoardButton.Visibility = _engine.Progress.ClassicCompletedLevels.Contains(round.Level) ? Visibility.Visible : Visibility.Collapsed;
        NextLevelButton.Visibility = round.Level < QuestionCatalog.LevelCount ? Visibility.Visible : Visibility.Collapsed;
        ResultsProgressButton.Visibility = round.Level == QuestionCatalog.LevelCount ? Visibility.Visible : Visibility.Collapsed;
        ArrangeResultActions(ResultsActions.ActualWidth);
        ShowPanel(ResultsPanel);
    }

    private async void PlayAgain_Click(object sender, RoutedEventArgs e)
    {
        if (_engine?.ActiveRound is { } round) await StartRoundAsync(round.Level, round.Mode);
    }

    private async void FullBoard_Click(object sender, RoutedEventArgs e)
    {
        if (_engine?.ActiveRound is { } round) await StartRoundAsync(round.Level, GameMode.FullBoard);
    }

    private async void NextLevel_Click(object sender, RoutedEventArgs e)
    {
        if (_engine?.ActiveRound is { } round && round.Level < _engine.Progress.HighestUnlockedLevel)
            await StartRoundAsync(round.Level + 1, GameMode.Classic);
    }

    private void Share_Click(object sender, RoutedEventArgs e)
    {
        if (_engine?.ActiveRound is not { Phase: RoundPhase.Complete } round) return;
        var level = F("LevelTitle", round.Level, LevelName(round.Level));
        var mode = ModeName(round.Mode);
        var hints = F("ShareHints", round.HintsUsed);
        SharePreview.Text = ShareContent.Build(round, level, mode, hints, T("ShareLegend"), T("ShareChallenge"), ShareContent.VerifiedStoreProductId);
        CardLevel.Text = level;
        CardScore.Text = $"{mode} · {round.Score}/100";
        CardHints.Text = hints;
        CardChallenge.Text = T("ShareChallenge");
        var matched = round.MatchedIds.ToHashSet(StringComparer.Ordinal);
        CardGrid.Text = string.Join("\n", Enumerable.Range(0, 3).Select(row =>
            string.Join(" ", round.TileIds.Skip(row * 3).Take(3).Select(id => matched.Contains(id) ? "■" : "□"))));
        ShareStatus.Text = "";
        ShowPanel(SharePanel);
    }

    private void ShareBack_Click(object sender, RoutedEventArgs e) => ShowResults();

    private async void Copy_Click(object sender, RoutedEventArgs e)
    {
        var result = await ShareAction.RunAsync(() =>
        {
            var data = new DataPackage();
            data.SetText(SharePreview.Text);
            Clipboard.SetContent(data);
            Clipboard.Flush();
            return Task.FromResult(true);
        });
        ShowShareStatus(result == ShareActionResult.Succeeded ? "Copied" : "CopyFailed");
    }

    private async void SavePng_Click(object sender, RoutedEventArgs e)
    {
        SavePngButton.IsEnabled = false;
        try
        {
            var result = await ShareAction.RunAsync(async () =>
            {
                var picker = new FileSavePicker
                {
                    SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                    SuggestedFileName = "ai-jargon-bingo"
                };
                picker.FileTypeChoices.Add("PNG", [".png"]);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(((App)Application.Current).MainWindow));
                var file = await picker.PickSaveFileAsync();
                if (file is null) return false;
                var bitmap = new RenderTargetBitmap();
                await bitmap.RenderAsync(ScoreCard, 1200, 630);
                if (bitmap.PixelWidth <= 0 || bitmap.PixelHeight <= 0)
                    throw new InvalidOperationException("The scorecard could not be rendered.");
                var buffer = await bitmap.GetPixelsAsync();
                var pixels = new byte[buffer.Length];
                using (var reader = DataReader.FromBuffer(buffer)) reader.ReadBytes(pixels);
                using var stream = await file.OpenAsync(FileAccessMode.ReadWrite);
                stream.Size = 0;
                var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
                encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
                    (uint)bitmap.PixelWidth, (uint)bitmap.PixelHeight, 96, 96, pixels);
                encoder.BitmapTransform.ScaledWidth = 1200;
                encoder.BitmapTransform.ScaledHeight = 630;
                encoder.BitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;
                await encoder.FlushAsync();
                return true;
            }, falseIsCancellation: true);
            ShowShareStatus(result switch
            {
                ShareActionResult.Succeeded => "Saved",
                ShareActionResult.Cancelled => "SaveCancelled",
                _ => "SaveImageFailed"
            });
        }
        finally
        {
            SavePngButton.IsEnabled = true;
        }
    }

    private async void LinkedIn_Click(object sender, RoutedEventArgs e) =>
        await OpenShareSiteAsync(ShareContent.LinkedInUrl);

    private async void X_Click(object sender, RoutedEventArgs e) =>
        await OpenShareSiteAsync(ShareContent.XUrl);

    private async Task OpenShareSiteAsync(string url)
    {
        var result = await ShareAction.RunAsync(async () => await Launcher.LaunchUriAsync(new Uri(url)));
        ShowShareStatus(result == ShareActionResult.Succeeded ? "BrowserOpened" : "BrowserFailed");
    }

    private void ShowShareStatus(string key)
    {
        ShareStatus.Text = T(key);
        Announce(ShareStatus);
    }

    private void ApplyLanguage()
    {
        _resourceContext.QualifierValues["Language"] = _engine?.Progress.Language ?? "en-US";
        PlayNav.Content = T("Play");
        GlossaryNav.Content = T("Glossary");
        ProgressNav.Content = T("Progress");
        SettingsNav.Content = T("Settings");
        LoadingText.Text = T("Loading");
        ErrorTitle.Text = T("LoadError");
        RetryButton.Content = T("Retry");
        PlayIntro.Text = T("Intro");
        PlayHeading.Text = T("ChooseLevel");
        MoreLevelsText.Text = T("MoreLevels");
        ContinueButton.Content = T("Continue");
        BoardBackButton.Content = T("BackPlay");
        HintButton.Content = T("Hint");
        ResultsTitle.Text = T("LevelComplete");
        ResultsMatches.Text = T("YourMatches");
        PlayAgainButton.Content = T("PlayAgain");
        FullBoardButton.Content = T("FullBoard");
        NextLevelButton.Content = T("NextLevel");
        ShareButton.Content = T("Share");
        ResultsPlayButton.Content = T("Play");
        ResultsProgressButton.Content = T("Progress");
        ShareBackButton.Content = T("BackResults");
        ShareTitle.Text = T("Share");
        ShareInstructions.Text = T("ShareInstructions");
        SharePreview.Header = T("SharePreview");
        AutomationProperties.SetName(SharePreview, T("SharePreview"));
        CopyButton.Content = T("CopyResult");
        SavePngButton.Content = T("SavePng");
        LinkedInButton.Content = T("OpenLinkedIn");
        XButton.Content = T("OpenX");
        GlossaryTitle.Text = T("Glossary");
        GlossarySearch.Header = T("Search");
        AutomationProperties.SetName(GlossarySearch, T("Search"));
        GlossaryEmpty.Text = T("NoResults");
        ProgressTitle.Text = T("Progress");
        SettingsTitle.Text = T("Settings");
        AboutText.Text = T("About");
        PrivacyLink.Content = T("PrivacyLink");
        ResetButton.Content = T("Reset");
        UpdateSettingsControls();
    }

    private void UpdateSettingsControls()
    {
        if (_engine is null) return;
        _updatingSettings = true;
        LanguagePicker.Header = T("Language");
        AutomationProperties.SetName(LanguagePicker, T("Language"));
        LanguagePicker.Items.Clear();
        LanguagePicker.Items.Add("English");
        LanguagePicker.Items.Add("Français");
        LanguagePicker.SelectedIndex = _engine.Progress.Language == "fr-FR" ? 1 : 0;
        ThemePicker.Header = T("Theme");
        AutomationProperties.SetName(ThemePicker, T("Theme"));
        ThemePicker.Items.Clear();
        ThemePicker.Items.Add(T("System"));
        ThemePicker.Items.Add(T("Light"));
        ThemePicker.Items.Add(T("Dark"));
        ThemePicker.SelectedIndex = _engine.Progress.Theme switch { "Light" => 1, "Dark" => 2, _ => 0 };
        SoundToggle.Header = T("Sound");
        SoundToggle.OnContent = T("SoundOn");
        SoundToggle.OffContent = T("SoundOff");
        SoundToggle.IsOn = _engine.Progress.SoundEnabled;
        _updatingSettings = false;
    }

    private void ApplyTheme()
    {
        if (_engine is null) return;
        if (XamlRoot?.Content is FrameworkElement root)
            root.RequestedTheme = _engine.Progress.Theme switch
            {
                "Light" => ElementTheme.Light,
                "Dark" => ElementTheme.Dark,
                _ => ElementTheme.Default
            };
    }

    private void ShowGlossary()
    {
        ShowPanel(GlossaryPanel);
        UpdateGlossary();
    }

    private void GlossarySearch_TextChanged(object sender, TextChangedEventArgs e) => UpdateGlossary();

    private void UpdateGlossary()
    {
        if (_catalog is null || GlossaryItems is null) return;
        GlossaryItems.Children.Clear();
        var search = GlossarySearch.Text.Trim();
        foreach (var question in _catalog.Questions)
        {
            var text = question.GetText(ContentLanguage);
            if (search.Length > 0 &&
                !text.Term.Contains(search, StringComparison.CurrentCultureIgnoreCase) &&
                !text.Clue.Contains(search, StringComparison.CurrentCultureIgnoreCase) &&
                !text.Explanation.Contains(search, StringComparison.CurrentCultureIgnoreCase)) continue;
            GlossaryItems.Children.Add(new TextBlock
            {
                Text = $"{text.Term} — {text.Explanation}",
                TextWrapping = TextWrapping.Wrap
            });
        }
        GlossaryEmpty.Visibility = GlossaryItems.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowProgress()
    {
        if (_engine is null) return;
        SeenCount.Text = F("SeenCount", _engine.Progress.DistinctTermsSeen);
        ProgressItems.Children.Clear();
        foreach (var level in Enumerable.Range(1, QuestionCatalog.LevelCount))
        {
            var classic = _engine.Progress.GetBestScore(level, GameMode.Classic);
            var full = _engine.Progress.GetBestScore(level, GameMode.FullBoard);
            ProgressItems.Children.Add(new TextBlock
            {
                Text = $"{F("LevelTitle", level, LevelName(level))}\n{F("Scores", classic is null ? T("NoScore") : $"{classic}/100", full is null ? T("NoScore") : $"{full}/100")}",
                TextWrapping = TextWrapping.Wrap
            });
        }
        ShowPanel(ProgressPanel);
    }

    private void ResultsProgress_Click(object sender, RoutedEventArgs e)
    {
        Navigation.SelectedItem = ProgressNav;
        ShowProgress();
    }

    private void ShowSettings()
    {
        UpdateSettingsControls();
        ShowPanel(SettingsPanel);
    }

    private async void Privacy_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = T("PrivacyLink"),
            Content = T("Privacy"),
            CloseButtonText = T("Close")
        };
        await dialog.ShowAsync();
    }

    private async void LanguagePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingSettings || _engine is null || LanguagePicker.SelectedIndex < 0) return;
        _engine.Progress.Language = LanguagePicker.SelectedIndex == 1 ? "fr-FR" : "en-US";
        ApplyLanguage();
        await SaveAsync();
    }

    private async void ThemePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingSettings || _engine is null || ThemePicker.SelectedIndex < 0) return;
        _engine.Progress.Theme = ThemePicker.SelectedIndex switch { 1 => "Light", 2 => "Dark", _ => "System" };
        ApplyTheme();
        await SaveAsync();
    }

    private async void SoundToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_updatingSettings || _engine is null) return;
        _engine.Progress.SoundEnabled = SoundToggle.IsOn;
        await SaveAsync();
    }

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (_catalog is null) return;
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = T("ResetTitle"),
            Content = T("ResetMessage"),
            PrimaryButtonText = T("Reset"),
            CloseButtonText = T("Cancel"),
            DefaultButton = ContentDialogButton.Close
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        _engine = new GameEngine(_catalog);
        ApplyLanguage();
        ApplyTheme();
        Navigation.SelectedItem = PlayNav;
        ShowPlay();
        await SaveAsync();
    }

    private void BoardLayout_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var wide = e.NewSize.Width >= 772;
        ClueColumn.Width = wide ? new GridLength(35, GridUnitType.Star) : new GridLength(1, GridUnitType.Star);
        TilesColumn.Width = wide ? new GridLength(65, GridUnitType.Star) : new GridLength(0);
        Grid.SetRow(TileGrid, wide ? 0 : 1);
        Grid.SetColumn(TileGrid, wide ? 1 : 0);
    }

    private void ResultsLayout_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var wide = e.NewSize.Width >= 772;
        ResultsTermsColumn.Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetRow(ResultsTermsCard, wide ? 0 : 1);
        Grid.SetColumn(ResultsTermsCard, wide ? 1 : 0);
    }

    private void ResultsActions_SizeChanged(object sender, SizeChangedEventArgs e) => ArrangeResultActions(e.NewSize.Width);

    private void ArrangeResultActions(double width)
    {
        var columns = width >= 800 ? 3 : width >= 500 ? 2 : 1;
        var visible = ResultsActions.Children.OfType<FrameworkElement>()
            .Where(item => item.Visibility == Visibility.Visible).ToList();
        ResultsActions.ColumnDefinitions.Clear();
        ResultsActions.RowDefinitions.Clear();
        for (var column = 0; column < columns; column++)
            ResultsActions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var row = 0; row < (visible.Count + columns - 1) / columns; row++)
            ResultsActions.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var index = 0; index < visible.Count; index++)
        {
            Grid.SetRow(visible[index], index / columns);
            Grid.SetColumn(visible[index], index % columns);
        }
    }

    private void TileGrid_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (FocusManager.GetFocusedElement(XamlRoot) is not Button focused) return;
        var index = _tileButtons.IndexOf(focused);
        if (index < 0) return;
        var step = e.Key switch
        {
            VirtualKey.Left when index % 3 > 0 => -1,
            VirtualKey.Right when index % 3 < 2 => 1,
            VirtualKey.Up when index >= 3 => -3,
            VirtualKey.Down when index < 6 => 3,
            _ => 0
        };
        if (step == 0) return;
        for (var next = index + step; next is >= 0 and < 9; next += step)
        {
            if (Math.Abs(step) == 1 && next / 3 != index / 3) break;
            if (_tileButtons[next].IsEnabled)
            {
                _tileButtons[next].Focus(FocusState.Keyboard);
                e.Handled = true;
                break;
            }
        }
    }

    private static void Announce(UIElement element) =>
        FrameworkElementAutomationPeer.FromElement(element)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
}
