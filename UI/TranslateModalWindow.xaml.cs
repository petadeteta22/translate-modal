using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PetaTranslator.Models;
using PetaTranslator.Services;

namespace PetaTranslator.UI;

public partial class TranslateModalWindow : Window
{
    private readonly AppSettings _settings;
    private readonly DiscordBridge _bridge;

    private readonly TranslationService _translator;
    private bool _isInitializing;
    private string? _firstRunTarget;
    private string _lastTryTranslation = "";
    private string? _updateReleaseUrl;
    private Version? _updateVersion;

    /// <summary>Alt+T is already used by another program.</summary>
    public bool OpenHotkeyTaken { get; set; }
    /// <summary>Alt+Shift+T is already used by another program.</summary>
    public bool ToggleHotkeyTaken { get; set; }

    public event Action? SettingsChanged;
    public event Action? UiLanguageChanged;
    public event Action<string>? ButtonPresetRequested;
    public event Action? HiddenByUser;
    public event Action? QuitRequested;

    public TranslateModalWindow(AppSettings settings, DiscordBridge bridge, TranslationService translator)
    {
        InitializeComponent();
        _settings = settings;
        _bridge = bridge;
        _translator = translator;

        LoadUiFromSettings();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
            Win32Native.EnableRoundedCorners(hwnd);
        UpdateWindowIcon(_settings.AutoTranslateOnSend && !_bridge.PausedForCurrentChat);
    }

    public void UpdateWindowIcon(bool autoActive)
    {
        try
        {
            using var bmp = App.RenderTranslateBadgeBitmap(64, autoActive);
            var hBitmap = bmp.GetHbitmap();
            try
            {
                var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap, IntPtr.Zero, Int32Rect.Empty,
                    System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                Icon = src;
            }
            finally
            {
                Win32Native.DeleteObject(hBitmap);
            }
        }
        catch { }
    }

    public void ApplyLocalization()
    {
        L.CurrentLang = _settings.UiLanguage;

        MinimizeBtn.ToolTip = L.T("tip.minimize");
        HelpBtn.ToolTip = L.T("tip.help");
        SettingsBtn.ToolTip = L.T("tip.settings");
        CloseBtn.ToolTip = L.T("tip.close");

        GuideTitleText.Text = L.T("guide.title");
        GuideOkBtn.Content = L.T("guide.ok");
        GuideS1B.Text = L.T("guide.step1.b");
        GuideS1T.Text = L.T("guide.step1.t");
        GuideS2B.Text = L.T("guide.step2.b");
        GuideS2T.Text = L.T("guide.step2.t");
        GuideS3B.Text = L.T("guide.step3.b");
        GuideS3T.Text = L.T("guide.step3.t");

        AutoTitleText.Text = L.T("auto.title");
        PauseChatBtn.ToolTip = L.T("pause.tip");
        LblFromText.Text = L.T("lbl.from");
        LblToText.Text = L.T("lbl.to");
        LblToneText.Text = L.T("lbl.tone");
        ToneNaturalBtn.Content = L.T("tone.natural");
        ToneGamerBtn.Content = L.T("tone.gamer");
        ToneFormalBtn.Content = L.T("tone.formal");
        FooterTipText.Text = (OpenHotkeyTaken, ToggleHotkeyTaken) switch
        {
            (true, true) => L.T("footer.both_hotkeys_taken"),
            (true, false) => L.T("footer.hotkey_taken"),
            (false, true) => L.T("footer.toggle_hotkey_taken"),
            _ => L.T("footer.tip")
        };
        TryLabelText.Text = L.T("try.label");
        TryPlaceholderText.Text = L.T("try.placeholder");
        TryBtn.Content = L.T("sel.translate");
        TryCopyBtn.Content = L.T("recv.copy");
        QuitBtn.Content = L.T("set.quit");
        if (_updateVersion != null)
            UpdateNoticeBtn.Content = L.F("update.available", _updateVersion.ToString(3));

        BackBtn.Content = L.T("app.back");
        SettingsSubtitleText.Text = L.T("app.settings");
        SecGeneralText.Text = L.T("set.sec.general");
        UiLangLabelText.Text = L.T("set.ui_lang");
        StartWithWindowsCheck.Content = L.T("set.startup");
        AutoMatchConvLangCheck.Content = L.T("set.auto_match");
        AutoMatchDescText.Text = L.T("set.auto_match_desc");
        NormalizeSlangCheck.Content = L.T("set.slang");
        FloatingButtonCheck.Content = L.T("set.float");
        ChibiOnBtnCheck.Content = L.T("set.chibi");
        PosLabelText.Text = L.T("set.pos_label");
        PresetCornerBtn.Content = L.T("set.pos_corner");
        PresetNoSideBtn.Content = L.T("set.pos_chat1");
        PresetWithSideBtn.Content = L.T("set.pos_chat2");
        ClearConvMemoryBtn.Content = L.F("set.clear_mem", _settings.ConversationLanguages.Count);
        NormalizeSlangCheck.Visibility = AppSettings.IsSameBaseLanguage(_settings.NativeLanguage, "pt-BR") ? Visibility.Visible : Visibility.Collapsed;

        SecReadText.Text = L.T("set.sec.read");
        SelectionPopupReadCheck.Content = L.T("set.sel_popup");
        AltClickReadCheck.Content = L.T("set.alt_click");
        F4HintText.Text = L.T("set.f4_hint");

        SecAppsText.Text = L.T("set.sec.apps");
        AppAllBrowsersCheck.Content = L.T("set.all_browsers");
        CustomAppsLabelText.Text = L.T("set.custom_apps");
        SaveAppsBtn.Content = L.T("set.save");

        AdvancedToggleBtn.Content = AdvancedDrawer.Visibility == Visibility.Visible
            ? L.T("set.adv_close")
            : L.T("set.adv_open");
        EngineLabelText.Text = L.T("set.engine");
        ApiNoteText.Text = L.T("set.api_note");
        SaveApiBtn.Content = L.T("set.save");

        UpdateAutoCardVisual();
        UpdatePauseChatButton();
    }

    public void LoadUiFromSettings()
    {
        _isInitializing = true;
        L.CurrentLang = _settings.UiLanguage;

        // Refresh language dropdown items with localized names and never offer native -> native in Target
        SourceLangCombo.ItemsSource = null;
        SourceLangCombo.ItemsSource = LanguageCatalog.SourceLanguages;

        var validTargets = LanguageCatalog.GetTargetLanguagesExcluding(_settings.SourceLang);
        TargetLangCombo.ItemsSource = null;
        TargetLangCombo.ItemsSource = validTargets;

        SourceLangCombo.SelectedItem = LanguageCatalog.Find(_settings.SourceLang, allowAuto: true);
        var selectedTgt = validTargets.FirstOrDefault(l => l.Code.Equals(_settings.TargetLang, StringComparison.OrdinalIgnoreCase))
            ?? validTargets[0];
        if (!selectedTgt.Code.Equals(_settings.TargetLang, StringComparison.OrdinalIgnoreCase))
            _settings.TargetLang = selectedTgt.Code;
        TargetLangCombo.SelectedItem = selectedTgt;

        SelectByTag(UiLangCombo, _settings.UiLanguage);
        SelectByTag(EngineCombo, _settings.Engine.ToString());

        AutoTranslateSwitch.IsChecked = _settings.AutoTranslateOnSend;
        StartWithWindowsCheck.IsChecked = StartupHelper.IsEnabled();
        AutoMatchConvLangCheck.IsChecked = _settings.AutoMatchConversationLanguage;
        NormalizeSlangCheck.IsChecked = _settings.NormalizeBrazilianSlang;
        FloatingButtonCheck.IsChecked = _settings.ShowFloatingButton;
        ChibiOnBtnCheck.IsChecked = _settings.UseChibiOnFloatingButton;
        SelectionPopupReadCheck.IsChecked = _settings.SelectionPopupReadMessages;
        AltClickReadCheck.IsChecked = _settings.AltClickReadMessages;

        AppDiscordCheck.IsChecked = _settings.EnableInDiscord;
        AppFacebookCheck.IsChecked = _settings.EnableInFacebookWeb;
        AppWhatsAppCheck.IsChecked = _settings.EnableInWhatsApp;
        AppSocialWebCheck.IsChecked = _settings.EnableInSocialWeb;
        AppAllBrowsersCheck.IsChecked = _settings.EnableInAllBrowsers;
        CustomAppsBox.Text = _settings.CustomAppFilters;

        CustomUrlBox.Text = _settings.CustomApiBaseUrl;
        CustomModelBox.Text = _settings.CustomApiModel;
        CustomKeyBox.Password = _settings.CustomApiKey;
        GeminiKeyBox.Password = _settings.GeminiApiKey;

        QuickGuideCard.Visibility = _settings.ShowOnboardingTip ? Visibility.Visible : Visibility.Collapsed;

        ApplyLocalization();
        RebuildQuickChips();
        UpdateTonePills();
        UpdateActiveTargetLabels();

        _isInitializing = false;
    }

    private void UpdateActiveTargetLabels()
    {
        var target = _bridge.FindBestTargetWindow();
        var fullLabel = target?.ConversationLabel ?? target?.DisplayName ?? "Chat";
        TargetAppBadgeText.Text = fullLabel;
        TargetAppPill.ToolTip = target?.DisplayName is string d && d != fullLabel ? $"{fullLabel} • {d}" : fullLabel;
        PauseChatBtn.IsEnabled = target != null;
        PauseChatBtn.Opacity = target != null ? 1.0 : 0.5;
        UpdatePauseChatButton();
    }

    private void UpdatePauseChatButton()
    {
        bool paused = _bridge.PausedForCurrentChat;
        if (paused)
        {
            PauseChatBtn.Content = L.T("pause.btn.on");
            PauseChatBtn.Background = new SolidColorBrush(Color.FromRgb(0x38, 0x3A, 0x40));
            PauseChatBtn.BorderBrush = new SolidColorBrush(Color.FromRgb(0xF0, 0xB2, 0x32));
            PauseChatBtn.Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0xB2, 0x32));
        }
        else
        {
            PauseChatBtn.Content = L.T("pause.btn");
            PauseChatBtn.Background = new SolidColorBrush(Color.FromRgb(0x23, 0x24, 0x28));
            PauseChatBtn.BorderBrush = new SolidColorBrush(Color.FromRgb(0x3F, 0x41, 0x47));
            PauseChatBtn.Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0x9B, 0xA4));
        }
    }

    public void RefreshFromExternalLanguageChange()
    {
        Dispatcher.Invoke(() =>
        {
            LoadUiFromSettings();
        });
    }

    public void OpenCenteredOnTarget()
    {
        LoadUiFromSettings();

        if (!_settings.FirstRunCompleted)
        {
            ShowFirstRunView();
        }
        else
        {
            ShowMainView();
        }

        var target = _bridge.FindBestTargetWindow();
        double approxH = _settings.FirstRunCompleted ? 420 : 355;
        var wa = SystemParameters.WorkArea;

        if (target != null && !Win32Native.IsIconic(target.Hwnd) && Win32Native.GetVisibleWindowRect(target.Hwnd, out var rect) && rect.Width > 300)
        {
            double scale = 1.0;
            try
            {
                uint dpi = Win32Native.GetDpiForWindow(target.Hwnd);
                if (dpi >= 96) scale = dpi / 96.0;
            }
            catch { }

            double dLeft = rect.Left / scale;
            double dTop = rect.Top / scale;
            double dW = rect.Width / scale;
            double dH = rect.Height / scale;

            Left = Math.Max(wa.Left + 8, Math.Min(dLeft + (dW - Width) / 2, wa.Right - Width - 8));
            double desiredTop = dTop + (dH - approxH) / 2;
            Top = Math.Max(wa.Top + 16, Math.Min(desiredTop, Math.Max(wa.Top + 16, wa.Bottom - approxH - 16)));
        }
        else
        {
            Left = wa.Left + (wa.Width - Width) / 2;
            Top = Math.Max(wa.Top + 16, wa.Top + (wa.Height - approxH) / 2);
        }

        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Show();
        Activate();
    }

    private void ShowFirstRunView()
    {
        FirstRunView.Visibility = Visibility.Visible;
        MainView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = Visibility.Collapsed;
        FirstRunLangPanel.Visibility = Visibility.Visible;
        FirstRunTargetPanel.Visibility = Visibility.Collapsed;
        HeaderTitleText.Text = "Translate";
        TargetAppPill.Visibility = Visibility.Collapsed;
        HeaderActionsPanel.Visibility = Visibility.Visible;
        MinimizeBtn.Visibility = Visibility.Collapsed;
        HelpBtn.Visibility = Visibility.Collapsed;
        SettingsBtn.Visibility = Visibility.Collapsed;
    }

    private void ShowMainView()
    {
        FirstRunView.Visibility = Visibility.Collapsed;
        MainView.Visibility = Visibility.Visible;
        SettingsView.Visibility = Visibility.Collapsed;
        HeaderTitleText.Text = L.T("app.title");
        TargetAppPill.Visibility = Visibility.Visible;
        HeaderActionsPanel.Visibility = Visibility.Visible;
        MinimizeBtn.Visibility = Visibility.Visible;
        HelpBtn.Visibility = Visibility.Visible;
        SettingsBtn.Visibility = Visibility.Visible;
    }

    private void ShowSettingsView()
    {
        LoadUiFromSettings();
        FirstRunView.Visibility = Visibility.Collapsed;
        MainView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = Visibility.Visible;
        HeaderTitleText.Text = L.T("app.settings");
        TargetAppPill.Visibility = Visibility.Collapsed;
        HeaderActionsPanel.Visibility = Visibility.Visible;
        MinimizeBtn.Visibility = Visibility.Visible;
        HelpBtn.Visibility = Visibility.Visible;
        SettingsBtn.Visibility = Visibility.Visible;
    }

    private void PickNativeLang_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string code)
        {
            _settings.ApplyNativeLanguage(code);
            _settings.Save();
            LoadUiFromSettings();
            UiLanguageChanged?.Invoke();
            ShowFirstRunTargetStep();
        }
    }

    // Second and last step of the first run: which language does the other person speak?
    private void ShowFirstRunTargetStep()
    {
        FirstRunLangPanel.Visibility = Visibility.Collapsed;
        FirstRunTargetPanel.Visibility = Visibility.Visible;
        FrTitleText.Text = L.T("first.title");
        FrAutoText.Text = L.T("first.auto");
        FrStartupText.Text = L.T("first.startup");
        FrPrivacyText.Text = L.T("first.privacy");
        FrBackBtn.Content = L.T("app.back");
        FrStartBtn.Content = L.T("first.start");
        FrStartBtn.IsEnabled = false;
        FrAutoCheck.IsChecked = true;
        FrStartupCheck.IsChecked = _settings.StartWithWindows && !StartupHelper.IsOptedOut();
        _firstRunTarget = null;

        FrTargetsGrid.Children.Clear();
        var options = _settings.QuickLanguages
            .Select(c => LanguageCatalog.Find(c))
            .Concat(LanguageCatalog.GetTargetLanguagesExcluding(_settings.NativeLanguage))
            .Distinct()
            .Take(6);
        foreach (var lang in options)
        {
            var btn = new Button
            {
                Content = lang.DisplayName,
                Style = (Style)FindResource("SecondaryButton"),
                Margin = new Thickness(4),
                Padding = new Thickness(8, 9, 8, 9),
                Tag = lang.Code
            };
            btn.Click += (_, _) =>
            {
                _firstRunTarget = lang.Code;
                foreach (Button b in FrTargetsGrid.Children)
                {
                    if (ReferenceEquals(b, btn)) b.Background = new SolidColorBrush(Color.FromRgb(0x58, 0x65, 0xF2));
                    else b.ClearValue(BackgroundProperty);
                }
                FrStartBtn.IsEnabled = true;
            };
            FrTargetsGrid.Children.Add(btn);
        }
    }

    private void FirstRunBack_Click(object sender, RoutedEventArgs e) => ShowFirstRunView();

    private void FirstRunStart_Click(object sender, RoutedEventArgs e)
    {
        if (_firstRunTarget == null) return;
        _settings.TargetLang = _firstRunTarget;
        _settings.AutoTranslateOnSend = FrAutoCheck.IsChecked == true;
        _settings.StartWithWindows = FrStartupCheck.IsChecked == true;
        _settings.FirstRunCompleted = true;
        _settings.ShowOnboardingTip = true;
        _settings.Save();
        StartupHelper.SetEnabled(_settings.StartWithWindows, startInBackground: true);

        LoadUiFromSettings();
        ShowMainView();
        SettingsChanged?.Invoke();
    }

    private void TryBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        TryTranslate_Click(sender, e);
    }

    // "Try it here": a safe first translation, nothing is sent to any chat
    private async void TryTranslate_Click(object sender, RoutedEventArgs e)
    {
        var text = TryBox.Text.Trim();
        if (text.Length == 0 || !TryBtn.IsEnabled) return;

        TryBtn.IsEnabled = false;
        _lastTryTranslation = "";
        TryCopyBtn.Visibility = Visibility.Collapsed;
        TryCopyBtn.Content = L.T("recv.copy");
        TryResultRow.Visibility = Visibility.Visible;
        TryResultText.Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0x9B, 0xA4));
        TryResultText.Text = L.T("recv.loading");
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            var res = await _translator.TranslateAsync(text, _settings.SourceLang, _settings.TargetLang, _settings, cts.Token);
            _lastTryTranslation = res.TranslatedText;
            TryResultText.Foreground = new SolidColorBrush(Color.FromRgb(0xA3, 0xE4, 0xBD));
            TryResultText.Text = res.TranslatedText;
            TryCopyBtn.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            TryResultText.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xA8, 0xAA));
            TryResultText.Text = L.FriendlyError(ex);
        }
        finally
        {
            TryBtn.IsEnabled = true;
        }
    }

    private async void TryCopy_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_lastTryTranslation)) return;
        try { Clipboard.SetText(_lastTryTranslation); } catch { }
        TryCopyBtn.Content = L.T("recv.copied");
        await Task.Delay(1200);
        TryCopyBtn.Content = L.T("recv.copy");
    }

    public void ShowUpdateAvailable(UpdateInfo info)
    {
        _updateVersion = info.LatestVersion;
        _updateReleaseUrl = info.ReleaseUrl;
        UpdateNoticeBtn.Content = L.F("update.available", info.LatestVersion.ToString(3));
        UpdateNoticeBtn.Visibility = Visibility.Visible;
    }

    private void UpdateNotice_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_updateReleaseUrl))
            UpdateChecker.OpenUrlSafely(_updateReleaseUrl);
    }

    private void Quit_Click(object sender, RoutedEventArgs e) => QuitRequested?.Invoke();

    private void HideByUser()
    {
        Hide();
        if (_settings.FirstRunCompleted) HiddenByUser?.Invoke();
    }

    private void UiLangCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (UiLangCombo.SelectedItem is ComboBoxItem item && item.Tag is string code)
        {
            _settings.ApplyNativeLanguage(code);
            _settings.FirstRunCompleted = true;
            _settings.Save();
            LoadUiFromSettings();
            HeaderTitleText.Text = L.T("app.settings");
            UiLanguageChanged?.Invoke();
            SettingsChanged?.Invoke();
        }
    }

    private void SettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        if (SettingsView.Visibility == Visibility.Visible)
            ShowMainView();
        else
            ShowSettingsView();
    }

    private void BackToMain_Click(object sender, RoutedEventArgs e) => ShowMainView();

    private void HelpBtn_Click(object sender, RoutedEventArgs e)
    {
        if (SettingsView.Visibility == Visibility.Visible)
            ShowMainView();

        QuickGuideCard.Visibility = QuickGuideCard.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void DismissGuide_Click(object sender, RoutedEventArgs e)
    {
        QuickGuideCard.Visibility = Visibility.Collapsed;
        if (_settings.ShowOnboardingTip)
        {
            _settings.ShowOnboardingTip = false;
            _settings.Save();
        }
    }

    private void RebuildQuickChips()
    {
        QuickChipsPanel.Children.Clear();
        foreach (var code in _settings.QuickLanguages)
        {
            // Never show a quick chip matching the user's own source/native language
            if (AppSettings.IsSameBaseLanguage(code, _settings.SourceLang))
                continue;

            var lang = LanguageCatalog.Find(code, allowAuto: false);
            bool isSelected = lang.Code.Equals(_settings.TargetLang, StringComparison.OrdinalIgnoreCase);

            var btn = new Button
            {
                Content = lang.ShortTag,
                ToolTip = lang.DisplayName,
                Style = (Style)FindResource("ChipButton"),
                Tag = lang.Code
            };
            if (isSelected)
            {
                btn.Background = new SolidColorBrush(Color.FromRgb(0x58, 0x65, 0xF2));
                btn.BorderBrush = new SolidColorBrush(Color.FromRgb(0x58, 0x65, 0xF2));
                btn.Foreground = Brushes.White;
            }
            btn.Click += (_, _) => TargetLangCombo.SelectedItem = lang;
            QuickChipsPanel.Children.Add(btn);
        }
    }

    private void UpdateTonePills()
    {
        StyleTonePill(ToneNaturalBtn, _settings.Tone is TranslationTone.FluidChat or TranslationTone.Faithful or TranslationTone.Creative);
        StyleTonePill(ToneGamerBtn, _settings.Tone == TranslationTone.GamerCasual);
        StyleTonePill(ToneFormalBtn, _settings.Tone == TranslationTone.Formal);
    }

    private static void StyleTonePill(Button btn, bool active)
    {
        if (active)
        {
            btn.Background = new SolidColorBrush(Color.FromRgb(0x38, 0x3A, 0x40));
            btn.BorderBrush = new SolidColorBrush(Color.FromRgb(0x58, 0x65, 0xF2));
            btn.Foreground = Brushes.White;
        }
        else
        {
            btn.Background = new SolidColorBrush(Color.FromRgb(0x23, 0x24, 0x28));
            btn.BorderBrush = new SolidColorBrush(Color.FromRgb(0x3F, 0x41, 0x47));
            btn.Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0x9B, 0xA4));
        }
    }

    private void ToneQuick_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && Enum.TryParse<TranslationTone>(btn.Tag?.ToString(), out var tone))
        {
            _settings.Tone = tone;
            _settings.Save();
            UpdateTonePills();
            SettingsChanged?.Invoke();
        }
    }

    private void UpdateAutoCardVisual()
    {
        if (_settings.AutoTranslateOnSend && _bridge.PausedForCurrentChat)
        {
            AutoCard.Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x26, 0x1E));
            AutoCard.BorderBrush = new SolidColorBrush(Color.FromRgb(0x9A, 0x7B, 0x2C));
            AutoHintText.Text = L.T("auto.hint.paused");
            AutoHintText.Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0xC6, 0x74));
        }
        else if (_settings.AutoTranslateOnSend)
        {
            AutoCard.Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x2F, 0x24));
            AutoCard.BorderBrush = new SolidColorBrush(Color.FromRgb(0x23, 0xA5, 0x5A));
            AutoHintText.Text = L.T("auto.hint.on");
            AutoHintText.Foreground = new SolidColorBrush(Color.FromRgb(0xA3, 0xE4, 0xBD));
        }
        else
        {
            AutoCard.Background = new SolidColorBrush(Color.FromRgb(0x23, 0x24, 0x28));
            AutoCard.BorderBrush = new SolidColorBrush(Color.FromRgb(0x35, 0x37, 0x3C));
            AutoHintText.Text = L.T("auto.hint.off");
            AutoHintText.Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0x9B, 0xA4));
        }
        UpdatePauseChatButton();
    }

    private static void SelectByTag(ComboBox combo, string tag)
    {
        foreach (ComboBoxItem item in combo.Items)
        {
            if (string.Equals(item.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = item;
                return;
            }
        }
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    private void AutoTranslateSwitch_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        _settings.AutoTranslateOnSend = AutoTranslateSwitch.IsChecked == true;
        _settings.Save();
        UpdateAutoCardVisual();
        SettingsChanged?.Invoke();
    }

    private void StartupCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool enable = StartWithWindowsCheck.IsChecked == true;
        if (StartupHelper.SetEnabled(enable, startInBackground: true))
        {
            _settings.StartWithWindows = enable;
            _settings.Save();
        }
        else
        {
            _isInitializing = true;
            StartWithWindowsCheck.IsChecked = StartupHelper.IsEnabled();
            _isInitializing = false;
        }
    }

    private void LangOrOption_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;

        bool sourceChanged = false;
        if (SourceLangCombo.SelectedItem is LanguageOption src && !src.Code.Equals(_settings.SourceLang, StringComparison.OrdinalIgnoreCase))
        {
            _settings.SourceLang = src.Code;
            sourceChanged = true;
        }

        if (TargetLangCombo.SelectedItem is LanguageOption tgt)
        {
            _settings.TargetLang = tgt.Code;
            if (_settings.AutoMatchConversationLanguage && _bridge.LastTarget != null)
            {
                _settings.ConversationLanguages[_bridge.LastTarget.ConversationKey] = tgt.Code;
                _bridge.PausedForCurrentChat = false;
            }
        }

        _settings.Save();
        if (sourceChanged)
        {
            LoadUiFromSettings();
        }
        else
        {
            RebuildQuickChips();
            UpdateAutoCardVisual();
            ClearConvMemoryBtn.Content = L.F("set.clear_mem", _settings.ConversationLanguages.Count);
        }
        SettingsChanged?.Invoke();
    }

    private void PauseChatBtn_Click(object sender, RoutedEventArgs e)
    {
        var target = _bridge.FindBestTargetWindow();
        if (target == null) return;

        bool nowPaused = !_bridge.PausedForCurrentChat;
        _bridge.PausedForCurrentChat = nowPaused;

        _settings.ConversationLanguages[target.ConversationKey] = nowPaused ? "off" : _settings.TargetLang;
        _settings.Save();
        UpdateAutoCardVisual();
        ClearConvMemoryBtn.Content = L.F("set.clear_mem", _settings.ConversationLanguages.Count);
        SettingsChanged?.Invoke();
    }

    private async void ClearConvMemory_Click(object sender, RoutedEventArgs e)
    {
        _settings.ConversationLanguages.Clear();
        _bridge.PausedForCurrentChat = false;
        _settings.Save();
        UpdateAutoCardVisual();
        SettingsChanged?.Invoke();
        ClearConvMemoryBtn.Content = L.T("set.cleared");
        await Task.Delay(1400);
        ClearConvMemoryBtn.Content = L.F("set.clear_mem", 0);
    }

    private void EngineCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (EngineCombo.SelectedItem is ComboBoxItem item && Enum.TryParse<TranslationEngine>(item.Tag?.ToString(), out var eng))
        {
            _settings.Engine = eng;
            _settings.Save();
            SettingsChanged?.Invoke();
        }
    }

    private void OptionCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        _settings.AutoMatchConversationLanguage = AutoMatchConvLangCheck.IsChecked == true;
        _settings.NormalizeBrazilianSlang = NormalizeSlangCheck.IsChecked == true;
        _settings.ShowFloatingButton = FloatingButtonCheck.IsChecked == true;
        _settings.UseChibiOnFloatingButton = ChibiOnBtnCheck.IsChecked == true;
        _settings.SelectionPopupReadMessages = SelectionPopupReadCheck.IsChecked == true;
        _settings.AltClickReadMessages = AltClickReadCheck.IsChecked == true;
        if (!_settings.AutoMatchConversationLanguage)
            _bridge.PausedForCurrentChat = false;
        _settings.Save();
        UpdateAutoCardVisual();
        SettingsChanged?.Invoke();
    }

    private void AppFilter_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        _settings.EnableInDiscord = AppDiscordCheck.IsChecked == true;
        _settings.EnableInFacebookWeb = AppFacebookCheck.IsChecked == true;
        _settings.EnableInWhatsApp = AppWhatsAppCheck.IsChecked == true;
        _settings.EnableInSocialWeb = AppSocialWebCheck.IsChecked == true;
        _settings.EnableInAllBrowsers = AppAllBrowsersCheck.IsChecked == true;
        _settings.Save();
        SettingsChanged?.Invoke();
    }

    private async void SaveCustomApps_Click(object sender, RoutedEventArgs e)
    {
        _settings.CustomAppFilters = CustomAppsBox.Text.Trim();
        _settings.Save();
        SettingsChanged?.Invoke();
        SaveAppsBtn.Content = L.T("set.saved");
        await Task.Delay(1400);
        SaveAppsBtn.Content = L.T("set.save");
    }

    private void ToggleAdvanced_Click(object sender, RoutedEventArgs e)
    {
        bool show = AdvancedDrawer.Visibility != Visibility.Visible;
        AdvancedDrawer.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        AdvancedToggleBtn.Content = show ? L.T("set.adv_close") : L.T("set.adv_open");
    }

    private async void SaveApiSettings_Click(object sender, RoutedEventArgs e)
    {
        _settings.CustomApiBaseUrl = CustomUrlBox.Text.Trim();
        _settings.CustomApiModel = CustomModelBox.Text.Trim();
        _settings.CustomApiKey = CustomKeyBox.Password.Trim();
        _settings.GeminiApiKey = GeminiKeyBox.Password.Trim();
        _settings.Save();
        SaveApiBtn.Content = L.T("set.saved");
        await Task.Delay(1400);
        SaveApiBtn.Content = L.T("set.save");
    }

    private void PresetNoSidebar_Click(object sender, RoutedEventArgs e) => ButtonPresetRequested?.Invoke("chat_no_sidebar");
    private void PresetWithSidebar_Click(object sender, RoutedEventArgs e) => ButtonPresetRequested?.Invoke("chat_with_sidebar");
    private void PresetBottomRight_Click(object sender, RoutedEventArgs e) => ButtonPresetRequested?.Invoke("bottom_right");

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (SettingsView.Visibility == Visibility.Visible)
                ShowMainView();
            else if (_settings.FirstRunCompleted)
                HideByUser();
            e.Handled = true;
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void TryBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        TryPlaceholderText.Visibility = string.IsNullOrEmpty(TryBox.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (!_settings.FirstRunCompleted)
            QuitRequested?.Invoke();
        else
            HideByUser();
    }
}
