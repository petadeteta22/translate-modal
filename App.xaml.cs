using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using PetaTranslator.Models;
using PetaTranslator.Services;
using PetaTranslator.UI;
using Forms = System.Windows.Forms;

namespace PetaTranslator;

public partial class App : Application
{
    private const int HOTKEY_OPEN_MODAL = 9001;
    private const int HOTKEY_TOGGLE_AUTO = 9002;
    private const int HOTKEY_TRANSLATE_SELECTION = 9003;

    private Mutex? _singleInstanceMutex;
    private AppSettings _settings = null!;
    private TranslationService _translator = null!;
    private DiscordBridge _bridge = null!;
    private TranslateModalWindow _modal = null!;
    private FloatingButtonWindow _floatingButton = null!;
    private ReceiveToastWindow _receiveToast = null!;
    private SelectionPopupWindow _selectionPopup = null!;

    private Forms.NotifyIcon? _trayIcon;
    private Forms.ToolStripMenuItem? _openMenuItem;
    private Forms.ToolStripMenuItem? _autoMenuItem;
    private Forms.ToolStripMenuItem? _floatMenuItem;
    private Forms.ToolStripMenuItem? _chibiBtnMenuItem;
    private Forms.ToolStripMenuItem? _posMenuItem;
    private Forms.ToolStripMenuItem? _posCornerItem;
    private Forms.ToolStripMenuItem? _posChat1Item;
    private Forms.ToolStripMenuItem? _posChat2Item;
    private Forms.ToolStripMenuItem? _exitMenuItem;

    private const string ShowEventName = "PetaTranslateModal_Show_v1";
    private EventWaitHandle? _showEvent;
    private bool _f4Registered;

    private HwndSource? _hotkeySource;
    private Icon? _currentTrayIconHandle;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Length > 0 && e.Args[0] == "--selftest")
        {
            _ = RunSelfTestAndExitAsync(e.Args.Length > 1 ? e.Args[1] : null);
            return;
        }

        bool startInBackground = Array.Exists(e.Args, a =>
            string.Equals(a, "--background", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));

        _settings = AppSettings.Load();
        L.CurrentLang = _settings.UiLanguage;

        if (AppSettings.IsRunningFromInsideZip(AppContext.BaseDirectory, Path.GetTempPath()))
        {
            MessageBox.Show(L.T("app.unzip"), L.T("app.title"), MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        _singleInstanceMutex = new Mutex(true, "PetaTranslateModal_SingleInstance_v1", out bool createdNew);
        if (!createdNew)
        {
            // Already open: just bring its window up instead of showing a message
            if (EventWaitHandle.TryOpenExisting(ShowEventName, out var running))
            {
                running.Set();
                running.Dispose();
                Shutdown();
                return;
            }
            MessageBox.Show(L.T("app.already_running"), L.T("app.title"), MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        ThreadPool.RegisterWaitForSingleObject(_showEvent, (_, _) => Dispatcher.BeginInvoke(() =>
        {
            _bridge.RefreshForegroundState();
            _modal.OpenCenteredOnTarget();
        }), null, Timeout.Infinite, executeOnlyOnce: false);

        _translator = new TranslationService();
        _bridge = new DiscordBridge(_settings) { AutoTranslateEnabled = _settings.AutoTranslateOnSend };

        _modal = new TranslateModalWindow(_settings, _bridge, _translator);
        _floatingButton = new FloatingButtonWindow(_settings, _bridge);
        _receiveToast = new ReceiveToastWindow();
        _selectionPopup = new SelectionPopupWindow();

        _modal.SettingsChanged += OnSettingsChanged;
        _modal.UiLanguageChanged += RefreshTrayMenuText;
        _modal.HiddenByUser += ShowHideNoticeOnce;
        _modal.QuitRequested += Shutdown;
        _modal.ButtonPresetRequested += preset => _floatingButton.ApplyPresetPosition(preset);
        _floatingButton.OpenModalRequested += OpenOrToggleModal;
        _floatingButton.ToggleAutoTranslateRequested += ToggleAutoTranslate;
        _bridge.AutoTranslateEnterIntercepted += () => _ = HandleAutoTranslateEnterAsync();
        _bridge.ConversationChanged += OnConversationChanged;
        _bridge.ActiveTargetChanged += match =>
        {
            if (!Dispatcher.HasShutdownStarted)
                Dispatcher.BeginInvoke(() => SetF4Active(match != null));
        };
        _bridge.MessageReadTriggeredAtPoint += pt => _ = HandleReadMessageAtPointAsync(pt);
        _bridge.SelectionGestureDetected += pt => Dispatcher.Invoke(() => _selectionPopup.ShowNear(pt));
        _bridge.PointerLeftDown += pt => Dispatcher.Invoke(() => _selectionPopup.HideIfClickOutside(pt));
        _selectionPopup.TranslateClicked += pt => _ = HandleTranslateCurrentSelectionAsync(pt);

        SetupTrayIcon();
        SetupGlobalHotkeys();
        if (_settings.FirstRunCompleted && _settings.StartWithWindows && !StartupHelper.IsOptedOut())
            StartupHelper.SetEnabled(true, startInBackground: true);
        _bridge.Start();

        _floatingButton.SyncPositionWithTarget();
        if (!startInBackground || !_settings.FirstRunCompleted)
            _modal.OpenCenteredOnTarget();
        _ = CheckForUpdatesSilentlyAsync();
    }

    private async Task CheckForUpdatesSilentlyAsync()
    {
        if (string.IsNullOrWhiteSpace(UpdateChecker.ReleasesApiUrl))
            return;

        await Task.Delay(2500);
        var info = await UpdateChecker.CheckAsync();
        if (info != null && !Dispatcher.HasShutdownStarted)
            _ = Dispatcher.BeginInvoke(() => _modal.ShowUpdateAvailable(info));
    }

    // The first time the window is hidden, say where the program went
    private void ShowHideNoticeOnce()
    {
        if (_settings.HideNoticeShown || _trayIcon == null) return;
        _settings.HideNoticeShown = true;
        _settings.Save();
        _trayIcon.ShowBalloonTip(7000, L.T("app.title"), L.T("hide.notice"), Forms.ToolTipIcon.Info);
    }

    // F4 is only taken while an enabled chat is in front, so it keeps working in games and other programs
    private void SetF4Active(bool active)
    {
        if (_hotkeySource == null || active == _f4Registered) return;
        if (active)
        {
            _f4Registered = Win32Native.RegisterHotKey(_hotkeySource.Handle, HOTKEY_TRANSLATE_SELECTION, Win32Native.MOD_NOREPEAT, (uint)Forms.Keys.F4);
        }
        else
        {
            Win32Native.UnregisterHotKey(_hotkeySource.Handle, HOTKEY_TRANSLATE_SELECTION);
            _f4Registered = false;
        }
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new Forms.NotifyIcon
        {
            Visible = true,
            Text = BuildTrayTooltip()
        };
        UpdateTrayIconGlyph();

        var menu = new Forms.ContextMenuStrip();

        _openMenuItem = new Forms.ToolStripMenuItem();
        _openMenuItem.Click += (_, _) => Dispatcher.Invoke(OpenOrToggleModal);
        menu.Items.Add(_openMenuItem);

        _autoMenuItem = new Forms.ToolStripMenuItem { Checked = _settings.AutoTranslateOnSend };
        _autoMenuItem.Click += (_, _) => Dispatcher.Invoke(ToggleAutoTranslate);
        menu.Items.Add(_autoMenuItem);

        _floatMenuItem = new Forms.ToolStripMenuItem { Checked = _settings.ShowFloatingButton };
        _floatMenuItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            _settings.ShowFloatingButton = !_settings.ShowFloatingButton;
            _settings.Save();
            OnSettingsChanged();
        });
        menu.Items.Add(_floatMenuItem);

        _chibiBtnMenuItem = new Forms.ToolStripMenuItem { Checked = _settings.UseChibiOnFloatingButton };
        _chibiBtnMenuItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            _settings.UseChibiOnFloatingButton = !_settings.UseChibiOnFloatingButton;
            _settings.Save();
            OnSettingsChanged();
        });
        menu.Items.Add(_chibiBtnMenuItem);

        _posMenuItem = new Forms.ToolStripMenuItem();
        _posCornerItem = new Forms.ToolStripMenuItem();
        _posCornerItem.Click += (_, _) => Dispatcher.Invoke(() => _floatingButton.ApplyPresetPosition("bottom_right"));
        _posChat1Item = new Forms.ToolStripMenuItem();
        _posChat1Item.Click += (_, _) => Dispatcher.Invoke(() => _floatingButton.ApplyPresetPosition("chat_no_sidebar"));
        _posChat2Item = new Forms.ToolStripMenuItem();
        _posChat2Item.Click += (_, _) => Dispatcher.Invoke(() => _floatingButton.ApplyPresetPosition("chat_with_sidebar"));
        _posMenuItem.DropDownItems.Add(_posCornerItem);
        _posMenuItem.DropDownItems.Add(_posChat1Item);
        _posMenuItem.DropDownItems.Add(_posChat2Item);
        menu.Items.Add(_posMenuItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        _exitMenuItem = new Forms.ToolStripMenuItem();
        _exitMenuItem.Click += (_, _) => Dispatcher.Invoke(Shutdown);
        menu.Items.Add(_exitMenuItem);

        RefreshTrayMenuText();

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left)
                Dispatcher.Invoke(OpenOrToggleModal);
        };
    }

    private void RefreshTrayMenuText()
    {
        L.CurrentLang = _settings.UiLanguage;
        if (_openMenuItem != null) _openMenuItem.Text = L.T("tray.open");
        if (_autoMenuItem != null) _autoMenuItem.Text = L.T("tray.auto");
        if (_floatMenuItem != null) _floatMenuItem.Text = L.T("tray.float");
        if (_chibiBtnMenuItem != null) _chibiBtnMenuItem.Text = L.T("tray.chibi");
        if (_posMenuItem != null) _posMenuItem.Text = L.T("tray.pos");
        if (_posCornerItem != null) _posCornerItem.Text = L.T("set.pos_corner");
        if (_posChat1Item != null) _posChat1Item.Text = L.T("set.pos_chat1");
        if (_posChat2Item != null) _posChat2Item.Text = L.T("set.pos_chat2");
        if (_exitMenuItem != null) _exitMenuItem.Text = L.T("tray.exit");
        if (_trayIcon != null) _trayIcon.Text = BuildTrayTooltip();
    }

    private void SetupGlobalHotkeys()
    {
        var p = new HwndSourceParameters("TranslateModal_Hotkeys")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0
        };
        _hotkeySource = new HwndSource(p);
        _hotkeySource.AddHook(HotkeyWndProc);

        var hwnd = _hotkeySource.Handle;
        _modal.OpenHotkeyTaken = !Win32Native.RegisterHotKey(hwnd, HOTKEY_OPEN_MODAL, Win32Native.MOD_ALT | Win32Native.MOD_NOREPEAT, (uint)Forms.Keys.T);
        _modal.ToggleHotkeyTaken = !Win32Native.RegisterHotKey(hwnd, HOTKEY_TOGGLE_AUTO, Win32Native.MOD_ALT | Win32Native.MOD_SHIFT | Win32Native.MOD_NOREPEAT, (uint)Forms.Keys.T);
    }

    private IntPtr HotkeyWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Native.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == HOTKEY_OPEN_MODAL)
            {
                OpenOrToggleModal();
                handled = true;
            }
            else if (id == HOTKEY_TOGGLE_AUTO)
            {
                ToggleAutoTranslate();
                handled = true;
            }
            else if (id == HOTKEY_TRANSLATE_SELECTION)
            {
                Win32Native.GetCursorPos(out var pt);
                _ = HandleTranslateCurrentSelectionAsync(pt);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void OpenOrToggleModal()
    {
        if (_modal.IsVisible && _modal.WindowState != WindowState.Minimized && _settings.FirstRunCompleted)
        {
            _modal.Hide();
            return;
        }

        _bridge.RefreshForegroundState();
        _modal.OpenCenteredOnTarget();
    }

    private void ToggleAutoTranslate()
    {
        _settings.AutoTranslateOnSend = !_settings.AutoTranslateOnSend;
        _settings.Save();
        OnSettingsChanged();

        var stateLabel = _settings.AutoTranslateOnSend ? $"Auto {L.T("state.on")}" : $"Auto {L.T("state.off")}";
        _floatingButton.ShowStatusToast(stateLabel, isError: false, durationMs: 1300);
    }

    private void OnSettingsChanged()
    {
        _bridge.AutoTranslateEnabled = _settings.AutoTranslateOnSend;
        _floatingButton.RefreshVisual();
        _floatingButton.SyncPositionWithTarget();

        if (_autoMenuItem != null) _autoMenuItem.Checked = _settings.AutoTranslateOnSend;
        if (_floatMenuItem != null) _floatMenuItem.Checked = _settings.ShowFloatingButton;
        if (_chibiBtnMenuItem != null) _chibiBtnMenuItem.Checked = _settings.UseChibiOnFloatingButton;
        if (_trayIcon != null) _trayIcon.Text = BuildTrayTooltip();
        UpdateTrayIconGlyph();
    }

    private async Task HandleAutoTranslateEnterAsync()
    {
        try
        {
            // Never translate native -> native
            if (AppSettings.IsSameBaseLanguage(_settings.SourceLang, _settings.TargetLang))
            {
                DiscordBridge.SendRawEnter();
                return;
            }

            var targetHwnd = _bridge.LastTarget?.Hwnd ?? IntPtr.Zero;
            if (targetHwnd != IntPtr.Zero && Win32Native.GetForegroundWindow() != targetHwnd)
                return;

            var (cutText, prevClip) = await _bridge.CutCurrentInputAsync(targetHwnd);

            if (string.IsNullOrEmpty(cutText))
            {
                await DiscordBridge.RestoreClipboardSnapshotAsync(prevClip);
                if (targetHwnd == IntPtr.Zero || Win32Native.GetForegroundWindow() == targetHwnd)
                    DiscordBridge.SendRawEnter();
                return;
            }

            if (TextPreprocessor.ShouldSkipAutoTranslate(cutText, _settings.SkipSlashCommandsAndUrls))
            {
                if (targetHwnd == IntPtr.Zero || Win32Native.GetForegroundWindow() == targetHwnd)
                    await _bridge.PasteToTargetAsync(cutText, pressEnter: true, focusTarget: false, previousClipboardToRestore: prevClip, expectedHwnd: targetHwnd);
                else
                    await DiscordBridge.RestoreClipboardSnapshotAsync(prevClip);
                return;
            }

            _floatingButton.ShowStatusToast(L.T("toast.translating"), isError: false, durationMs: 10000);

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var res = await _translator.TranslateAsync(cutText, _settings.SourceLang, _settings.TargetLang, _settings, cts.Token);

                bool pasted = await _bridge.PasteToTargetAsync(res.TranslatedText, pressEnter: true, focusTarget: false, previousClipboardToRestore: prevClip, expectedHwnd: targetHwnd);
                if (pasted)
                {
                    _floatingButton.ShowStatusToast("✓", isError: false, durationMs: 1100);
                }
                else
                {
                    await DiscordBridge.SetClipboardTextSafeAsync(res.TranslatedText);
                    _floatingButton.ShowStatusToast(L.T("toast.focus_lost"), isError: true, durationMs: 7000);
                }
            }
            catch (Exception ex)
            {
                bool restored = await _bridge.PasteToTargetAsync(cutText, pressEnter: false, focusTarget: false, previousClipboardToRestore: prevClip, expectedHwnd: targetHwnd);
                if (!restored)
                    await DiscordBridge.SetClipboardTextSafeAsync(cutText);
                var keepMsg = restored ? L.T("toast.error_kept") : L.T("toast.error_copied");
                _floatingButton.ShowStatusToast($"{L.FriendlyError(ex)} {keepMsg}", isError: true, durationMs: 7000);
            }
        }
        finally
        {
            _bridge.ReleaseAutoTranslateBusy();
        }
    }

    private void OnConversationChanged(TargetWindowMatch match)
    {
        if (!_settings.AutoMatchConversationLanguage)
        {
            _bridge.PausedForCurrentChat = false;
            return;
        }

        if (_settings.ConversationLanguages.TryGetValue(match.ConversationKey, out var savedLang))
        {
            if (savedLang.Equals("off", StringComparison.OrdinalIgnoreCase))
            {
                _bridge.PausedForCurrentChat = true;
                Dispatcher.Invoke(() =>
                {
                    OnSettingsChanged();
                    _modal.RefreshFromExternalLanguageChange();
                    if (_settings.AutoTranslateOnSend)
                        _floatingButton.ShowStatusToast(L.F("toast.paused_here", L.NativeShortTag(_settings.NativeLanguage)), isError: false, durationMs: 1300);
                });
                return;
            }

            _bridge.PausedForCurrentChat = false;
            bool changed = !_settings.TargetLang.Equals(savedLang, StringComparison.OrdinalIgnoreCase);
            if (changed)
            {
                _settings.TargetLang = savedLang;
                _settings.Save();
            }

            var tag = LanguageCatalog.Find(savedLang).ShortTag;
            Dispatcher.Invoke(() =>
            {
                OnSettingsChanged();
                _modal.RefreshFromExternalLanguageChange();
                if (changed)
                    _floatingButton.ShowStatusToast($"{match.ConversationLabel} • {tag}", isError: false, durationMs: 1400);
            });
        }
        else
        {
            bool wasPaused = _bridge.PausedForCurrentChat;
            _bridge.PausedForCurrentChat = false;
            if (wasPaused)
            {
                Dispatcher.Invoke(() =>
                {
                    OnSettingsChanged();
                    _modal.RefreshFromExternalLanguageChange();
                });
            }
        }
    }

    private string? LearnConversationLanguageIfForeign(string? detectedSource)
    {
        if (!_settings.AutoMatchConversationLanguage)
            return null;

        var matched = LanguageCatalog.MatchDetectedLanguage(detectedSource);
        if (matched == null)
            return null;

        // Never switch target to the user's own native language
        if (AppSettings.IsSameBaseLanguage(matched.Code, _settings.NativeLanguage))
            return null;

        _bridge.PausedForCurrentChat = false;
        _settings.TargetLang = matched.Code;

        var conv = _bridge.LastTarget;
        if (conv != null)
        {
            _settings.ConversationLanguages[conv.ConversationKey] = matched.Code;
        }
        _settings.Save();

        Dispatcher.Invoke(() =>
        {
            OnSettingsChanged();
            _modal.RefreshFromExternalLanguageChange();
        });

        return matched.ShortTag;
    }

    private async Task HandleReadMessageAtPointAsync(Win32Native.POINT pt)
    {
        try
        {
            var text = await _bridge.ReadMessageAtPointAsync(pt);
            if (string.IsNullOrWhiteSpace(text))
                return;

            Dispatcher.Invoke(() => _receiveToast.ShowLoadingAt(pt));

            try
            {
                var res = await _translator.TranslateAsync(text, "auto", _settings.ReceiveTargetLang, _settings);
                var switched = LearnConversationLanguageIfForeign(res.DetectedSource);
                Dispatcher.Invoke(() => _receiveToast.ShowResultAt(res.TranslatedText, res.DetectedSource, res.ElapsedMs, pt, switched));
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => _receiveToast.ShowErrorAt(L.FriendlyError(ex), pt));
            }
        }
        finally
        {
            _bridge.ReleaseMessageReadBusy();
        }
    }

    private async Task HandleTranslateCurrentSelectionAsync(Win32Native.POINT pt)
    {
        var selected = await _bridge.CopySelectionSafeAsync();
        if (string.IsNullOrWhiteSpace(selected))
        {
            Dispatcher.Invoke(() => _receiveToast.ShowErrorAt(L.T("recv.select_first"), pt));
            return;
        }

        Dispatcher.Invoke(() => _receiveToast.ShowLoadingAt(pt));
        try
        {
            var res = await _translator.TranslateAsync(selected.Trim(), "auto", _settings.ReceiveTargetLang, _settings);
            var switched = LearnConversationLanguageIfForeign(res.DetectedSource);
            Dispatcher.Invoke(() => _receiveToast.ShowResultAt(res.TranslatedText, res.DetectedSource, res.ElapsedMs, pt, switched));
        }
        catch (Exception ex)
        {
            Dispatcher.Invoke(() => _receiveToast.ShowErrorAt(L.FriendlyError(ex), pt));
        }
    }

    private string BuildTrayTooltip()
    {
        var tgt = _bridge?.PausedForCurrentChat == true
            ? L.NativeShortTag(_settings.NativeLanguage)
            : LanguageCatalog.Find(_settings.TargetLang).ShortTag;
        var auto = _settings.AutoTranslateOnSend ? L.T("state.on") : L.T("state.off");
        return $"Translate ({tgt}) • {auto}";
    }

    private static Bitmap LoadEmbeddedBadgeBitmap(bool autoActive, int size)
    {
        var resName = autoActive ? "Assets/chibi-translate.png" : "Assets/chibi-translate-off.png";
        var uri = new Uri($"pack://application:,,,/{resName}");
        var sri = GetResourceStream(uri);
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);
        if (sri != null)
        {
            using var stream = sri.Stream;
            using var src = Image.FromStream(stream);
            g.DrawImage(src, 0, 0, size, size);
        }
        return bmp;
    }

    internal static Bitmap RenderTranslateBadgeBitmap(int size, bool autoActive)
    {
        return LoadEmbeddedBadgeBitmap(autoActive, size);
    }

    private void UpdateTrayIconGlyph()
    {
        if (_trayIcon == null) return;

        bool active = _settings.AutoTranslateOnSend && !(_bridge?.PausedForCurrentChat ?? false);
        using var bmp = RenderTranslateBadgeBitmap(32, active);

        var hIcon = bmp.GetHicon();
        Icon newIcon;
        using (var tmp = Icon.FromHandle(hIcon))
        {
            newIcon = (Icon)tmp.Clone();
        }
        Win32Native.DestroyIcon(hIcon);

        var old = _currentTrayIconHandle;
        _currentTrayIconHandle = newIcon;
        _trayIcon.Icon = newIcon;
        old?.Dispose();

        _modal?.UpdateWindowIcon(active);
    }

    private async Task RunSelfTestAndExitAsync(string? outFile)
    {
        var lines = new List<string>();
        try
        {
            var svc = new TranslationService();
            var cfg = new AppSettings();

            // Verify native -> native bypass (0ms direct)
            var direct = await svc.TranslateAsync("fala mano", "pt-BR", "pt-BR", cfg);
            lines.Add($"[NATIVE->NATIVE] engine={direct.EngineUsed} ms={direct.ElapsedMs} text={direct.TranslatedText}");

            // Verify TR -> PT and PT -> TR
            var trToPt = await svc.TranslateAsync("burada gece dostum 😂", "auto", "pt-BR", cfg);
            lines.Add($"[TR->PT | {trToPt.EngineUsed} | {trToPt.ElapsedMs}ms | det={trToPt.DetectedSource}] {trToPt.TranslatedText}");

            // Verify all 4 UI languages load cleanly
            foreach (var lang in new[] { "pt-BR", "en-US", "es-419", "tr-TR" })
            {
                L.CurrentLang = lang;
                lines.Add($"[UI {lang}] auto='{L.T("auto.title")}' | btn='{L.T("sel.translate")}'");
            }

            lines.Add("SELFTEST: OK");
        }
        catch (Exception ex)
        {
            lines.Add("SELFTEST ERROR: " + ex);
        }

        if (!string.IsNullOrWhiteSpace(outFile))
            File.WriteAllLines(outFile, lines);

        Shutdown(0);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_hotkeySource != null)
        {
            Win32Native.UnregisterHotKey(_hotkeySource.Handle, HOTKEY_OPEN_MODAL);
            Win32Native.UnregisterHotKey(_hotkeySource.Handle, HOTKEY_TOGGLE_AUTO);
            Win32Native.UnregisterHotKey(_hotkeySource.Handle, HOTKEY_TRANSLATE_SELECTION);
            _hotkeySource.Dispose();
        }

        _bridge?.Dispose();
        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _currentTrayIconHandle?.Dispose();
        _showEvent?.Dispose();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
