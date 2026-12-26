using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using PetaTranslator.Models;

namespace PetaTranslator.Services;

public sealed record TargetWindowMatch(
    IntPtr Hwnd,
    string ProfileKey,
    string DisplayName,
    bool IsBrowser,
    string ConversationKey,
    string ConversationLabel);

public sealed record ClipboardSnapshot(
    string? Text,
    System.Windows.Media.Imaging.BitmapSource? Image,
    System.Collections.Specialized.StringCollection? FileDropList,
    bool HasUnsupportedContent);

/// <summary>
/// Multi-app window bridge (Discord Phoenix, Facebook/Messenger Web, WhatsApp, custom apps):
/// - Detects when an enabled target app/tab is in the foreground
/// - Intercepts plain Enter inside enabled targets when Auto-Translate is ON
/// - Safely reads/replaces/sends text while preserving the user's clipboard
/// </summary>
public sealed class DiscordBridge : IDisposable
{
    private static readonly string[] DiscordProcessNames =
        { "Discord", "DiscordCanary", "DiscordPTB", "Vesktop", "Equibop" };

    private static readonly string[] BrowserProcessNames =
        { "brave", "chrome", "msedge", "firefox", "opera", "vivaldi", "zen", "arc", "waterfox" };

    private static readonly string[] FacebookKeywords =
        { "facebook", "messenger" };

    private static readonly string[] SocialKeywords =
        { "instagram", "twitter", " / x", "twitch", "youtube", "reddit", "tiktok", "telegram", "discord" };

    private readonly AppSettings _settings;
    private readonly ConcurrentDictionary<uint, string> _pidNameCache = new();
    private readonly uint _ownPid = (uint)Environment.ProcessId;

    private Win32Native.LowLevelKeyboardProc? _kbProc;
    private IntPtr _kbHook = IntPtr.Zero;

    private Win32Native.LowLevelMouseProc? _mouseProc;
    private IntPtr _mouseHook = IntPtr.Zero;

    private Win32Native.WinEventDelegate? _fgProc;
    private IntPtr _fgHook = IntPtr.Zero;
    private IntPtr _moduleHandle = IntPtr.Zero;
    private volatile bool _started;

    private volatile bool _isTargetForeground;
    private volatile bool _isDiscordCurrentForeground;
    private volatile bool _autoTranslateEnabled;
    private volatile bool _pausedForCurrentChat;
    private string _lastConversationKey = "";
    private int _isBusy;
    private int _isReadingMessage;

    // Smart text-selection gesture tracking (drag-select or double/triple-click)
    private Win32Native.POINT _mouseDownPt;
    private long _mouseDownTicks;
    private Win32Native.POINT _lastUpPt;
    private long _lastUpTicks;
    private bool _trackingLeftDown;

    public TargetWindowMatch? LastTarget { get; private set; }
    public string LastNonOwnProcessName { get; private set; } = "";
    public bool IsTargetForeground => _isTargetForeground;

    public bool AutoTranslateEnabled
    {
        get => _autoTranslateEnabled;
        set => _autoTranslateEnabled = value;
    }

    public bool PausedForCurrentChat
    {
        get => _pausedForCurrentChat;
        set => _pausedForCurrentChat = value;
    }

    public event Action<TargetWindowMatch?>? ActiveTargetChanged;
    public event Action<TargetWindowMatch>? ConversationChanged;
    public event Action? AutoTranslateEnterIntercepted;
    public event Action<Win32Native.POINT>? MessageReadTriggeredAtPoint;
    public event Action<Win32Native.POINT>? SelectionGestureDetected;
    public event Action<Win32Native.POINT>? PointerLeftDown;

    public DiscordBridge(AppSettings settings)
    {
        _settings = settings;
    }

    public void Start()
    {
        using var curProc = Process.GetCurrentProcess();
        using var curMod = curProc.MainModule;
        _moduleHandle = Win32Native.GetModuleHandle(curMod?.ModuleName);

        _kbProc = OnLowLevelKeyboard;
        _mouseProc = OnLowLevelMouse;
        _started = true;

        _fgProc = OnWinEvent;
        _fgHook = Win32Native.SetWinEventHook(
            Win32Native.EVENT_SYSTEM_FOREGROUND,
            Win32Native.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero,
            _fgProc,
            0, 0,
            Win32Native.WINEVENT_OUTOFCONTEXT);

        RefreshForegroundState();
    }

    // Only keep global keyboard/mouse hooks installed while an enabled chat is in front.
    // Outside chats (games with anti-cheat, banking, password managers), zero hooks are active.
    private void SyncInputHooks(bool shouldBeActive)
    {
        if (!_started) return;
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            if (!dispatcher.HasShutdownStarted)
                dispatcher.BeginInvoke(() => SyncInputHooks(shouldBeActive));
            return;
        }

        if (shouldBeActive)
        {
            if (_kbHook == IntPtr.Zero && _kbProc != null)
                _kbHook = Win32Native.SetWindowsHookEx(Win32Native.WH_KEYBOARD_LL, _kbProc, _moduleHandle, 0);
            if (_mouseHook == IntPtr.Zero && _mouseProc != null)
                _mouseHook = Win32Native.SetWindowsHookEx(Win32Native.WH_MOUSE_LL, _mouseProc, _moduleHandle, 0);
        }
        else
        {
            if (_kbHook != IntPtr.Zero)
            {
                Win32Native.UnhookWindowsHookEx(_kbHook);
                _kbHook = IntPtr.Zero;
            }
            if (_mouseHook != IntPtr.Zero)
            {
                Win32Native.UnhookWindowsHookEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
            }
            _trackingLeftDown = false;
        }
    }

    /// <summary>
    /// Re-evaluates the current foreground window (also catches browser tab switches,
    /// e.g. switching from YouTube to Facebook inside Brave!).
    /// </summary>
    public TargetWindowMatch? RefreshForegroundState()
    {
        var fg = Win32Native.GetForegroundWindow();
        return UpdateForeground(fg);
    }

    private void OnWinEvent(
        IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (eventType == Win32Native.EVENT_SYSTEM_FOREGROUND)
        {
            UpdateForeground(hwnd);
        }
    }

    private TargetWindowMatch? UpdateForeground(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            _isTargetForeground = false;
            _isDiscordCurrentForeground = false;
            SyncInputHooks(false);
            ActiveTargetChanged?.Invoke(null);
            return null;
        }

        Win32Native.GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == _ownPid)
        {
            // Keep LastTarget intact when our modal or floating button is active,
            // and uninstall hooks so interacting with our UI never intercepts keys.
            _isTargetForeground = false;
            _isDiscordCurrentForeground = false;
            SyncInputHooks(false);
            return LastTarget;
        }

        var procName = GetProcessName(pid);
        if (!string.IsNullOrEmpty(procName) && !procName.Equals("explorer", StringComparison.OrdinalIgnoreCase))
            LastNonOwnProcessName = procName;

        var match = MatchWindow(hwnd, procName);
        _isTargetForeground = match != null;
        _isDiscordCurrentForeground = match != null && match.ProfileKey == "discord";
        SyncInputHooks(match != null);
        if (match != null)
        {
            LastTarget = match;
            if (!string.Equals(_lastConversationKey, match.ConversationKey, StringComparison.OrdinalIgnoreCase))
            {
                _lastConversationKey = match.ConversationKey;
                ConversationChanged?.Invoke(match);
            }
        }

        ActiveTargetChanged?.Invoke(match);
        return match;
    }

    public bool IsOwnWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return false;
        Win32Native.GetWindowThreadProcessId(hwnd, out uint pid);
        return pid == _ownPid;
    }

    public TargetWindowMatch? MatchWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !Win32Native.IsWindow(hwnd)) return null;
        Win32Native.GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == 0 || pid == _ownPid) return null;
        return MatchWindow(hwnd, GetProcessName(pid));
    }

    private static string NormalizeWindowTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return string.Empty;
        // Strip leading unread badges like "(12) ", "• ", "● ", "* "
        var s = System.Text.RegularExpressions.Regex.Replace(title.Trim(), @"^(?:\(\d+\+?\)\s*|[•●*]\s*)+", "");
        // Strip common trailing app/browser suffixes
        foreach (var suffix in new[] { " - Discord", " - Brave", " - Google Chrome", " - Microsoft Edge", " - Mozilla Firefox", " - Opera", " - Vivaldi" })
        {
            if (s.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                s = s[..^suffix.Length].Trim();
        }
        return s.Trim();
    }

    private static (string Key, string Label) BuildConversationId(string profileKey, string rawTitle, string fallbackLabel)
    {
        var clean = NormalizeWindowTitle(rawTitle);
        if (string.IsNullOrWhiteSpace(clean))
            return (profileKey, fallbackLabel);

        // Short friendly label for UI badge
        var label = clean.Length > 26 ? clean[..26].TrimEnd() + "…" : clean;
        return ($"{profileKey}|{clean}", label);
    }

    private TargetWindowMatch? MatchWindow(IntPtr hwnd, string procName)
    {
        if (string.IsNullOrEmpty(procName)) return null;

        string title = Win32Native.GetWindowTitle(hwnd);
        string titleLower = title.ToLowerInvariant();

        // 1. Discord (Phoenix / Desktop / Vesktop)
        if (_settings.EnableInDiscord &&
            DiscordProcessNames.Any(d => d.Equals(procName, StringComparison.OrdinalIgnoreCase)))
        {
            var (convKey, convLabel) = BuildConversationId("discord", title, "Discord");
            return new TargetWindowMatch(hwnd, "discord", "Discord", IsBrowser: false, convKey, convLabel);
        }

        bool isBrowser = BrowserProcessNames.Any(b => b.Equals(procName, StringComparison.OrdinalIgnoreCase));

        // 2. WhatsApp (Native UWP/WebView2 or Web tab)
        if (_settings.EnableInWhatsApp)
        {
            bool isWaProc = procName.StartsWith("WhatsApp", StringComparison.OrdinalIgnoreCase);
            bool isWaTitle = titleLower.Contains("whatsapp");
            if (isWaProc || (isWaTitle && (isBrowser || procName.Equals("msedgewebview2", StringComparison.OrdinalIgnoreCase) || procName.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase))))
            {
                var disp = isBrowser ? $"WhatsApp ({FormatBrowserName(procName)})" : "WhatsApp";
                var (convKey, convLabel) = BuildConversationId("whatsapp", title, "WhatsApp");
                return new TargetWindowMatch(hwnd, "whatsapp", disp, IsBrowser: true, convKey, convLabel);
            }
        }

        // 3. Facebook / Messenger Web
        if (_settings.EnableInFacebookWeb && isBrowser && FacebookKeywords.Any(k => titleLower.Contains(k)))
        {
            var label = titleLower.Contains("messenger") ? "Messenger" : "Facebook";
            var (convKey, convLabel) = BuildConversationId("facebook", title, label);
            return new TargetWindowMatch(hwnd, "facebook", $"{label} ({FormatBrowserName(procName)})", IsBrowser: true, convKey, convLabel);
        }

        // 4. Social Web (Instagram, X, Twitch, YouTube, Reddit, Telegram Web, Discord Web)
        if (_settings.EnableInSocialWeb && isBrowser)
        {
            foreach (var kw in SocialKeywords)
            {
                if (titleLower.Contains(kw))
                {
                    var clean = kw.Trim().TrimStart('/').Trim();
                    var nice = char.ToUpper(clean[0]) + clean[1..];
                    var (convKey, convLabel) = BuildConversationId("browser", title, nice);
                    return new TargetWindowMatch(hwnd, "browser", $"{nice} ({FormatBrowserName(procName)})", IsBrowser: true, convKey, convLabel);
                }
            }
        }

        // 5. Custom comma-separated filters (matches either process name or window title substring)
        if (!string.IsNullOrWhiteSpace(_settings.CustomAppFilters))
        {
            var tokens = _settings.CustomAppFilters
                .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var tok in tokens)
            {
                if (tok.Length < 2) continue;
                if (procName.Contains(tok, StringComparison.OrdinalIgnoreCase) ||
                    titleLower.Contains(tok.ToLowerInvariant()))
                {
                    var pk = $"custom:{tok.ToLowerInvariant()}";
                    var (convKey, convLabel) = BuildConversationId(pk, title, procName);
                    return new TargetWindowMatch(hwnd, pk, procName, IsBrowser: isBrowser, convKey, convLabel);
                }
            }
        }

        // 6. All browser tabs (optional)
        if (_settings.EnableInAllBrowsers && isBrowser)
        {
            var bn = FormatBrowserName(procName);
            var (convKey, convLabel) = BuildConversationId("browser", title, bn);
            return new TargetWindowMatch(hwnd, "browser", bn, IsBrowser: true, convKey, convLabel);
        }

        return null;
    }

    public TargetWindowMatch? FindBestTargetWindow()
    {
        if (LastTarget != null && Win32Native.IsWindow(LastTarget.Hwnd))
        {
            var refreshed = MatchWindow(LastTarget.Hwnd);
            if (refreshed != null)
            {
                LastTarget = refreshed;
                return refreshed;
            }
        }

        // Fallback: look for Discord window if running
        if (_settings.EnableInDiscord)
        {
            foreach (var name in DiscordProcessNames)
            {
                foreach (var p in Process.GetProcessesByName(name))
                {
                    try
                    {
                        if (p.MainWindowHandle != IntPtr.Zero)
                        {
                            var t = Win32Native.GetWindowTitle(p.MainWindowHandle);
                            var (ck, cl) = BuildConversationId("discord", t, "Discord");
                            var m = new TargetWindowMatch(p.MainWindowHandle, "discord", "Discord", IsBrowser: false, ck, cl);
                            LastTarget = m;
                            return m;
                        }
                    }
                    finally { p.Dispose(); }
                }
            }
        }

        return null;
    }

    private static string FormatBrowserName(string proc) => proc.ToLowerInvariant() switch
    {
        "brave" => "Brave",
        "chrome" => "Chrome",
        "msedge" => "Edge",
        "firefox" => "Firefox",
        "opera" => "Opera",
        "vivaldi" => "Vivaldi",
        "zen" => "Zen",
        _ => proc
    };

    private string GetProcessName(uint pid)
    {
        if (pid == 0 || pid == _ownPid) return string.Empty;
        return _pidNameCache.GetOrAdd(pid, id =>
        {
            try
            {
                using var proc = Process.GetProcessById((int)id);
                return proc.ProcessName;
            }
            catch
            {
                return string.Empty;
            }
        });
    }

    private IntPtr OnLowLevelKeyboard(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)Win32Native.WM_KEYDOWN)
        {
            var info = Marshal.PtrToStructure<Win32Native.KBDLLHOOKSTRUCT>(lParam);
            bool isPhysical = (info.flags & Win32Native.LLKHF_INJECTED) == 0;

            // Auto-Translate on plain Enter inside active target apps (unless paused for this native-PT chat!)
            if (isPhysical
                && _autoTranslateEnabled
                && !_pausedForCurrentChat
                && _isTargetForeground
                && info.vkCode == Win32Native.VK_RETURN
                && !Win32Native.IsKeyDown(Win32Native.VK_SHIFT)
                && !Win32Native.IsKeyDown(Win32Native.VK_CONTROL)
                && !Win32Native.IsKeyDown(Win32Native.VK_MENU))
            {
                if (Interlocked.CompareExchange(ref _isBusy, 1, 0) == 0)
                {
                    ThreadPool.QueueUserWorkItem(_ => AutoTranslateEnterIntercepted?.Invoke());
                    return (IntPtr)1; // Consume Enter
                }
            }
        }

        return Win32Native.CallNextHookEx(_kbHook, nCode, wParam, lParam);
    }

    private IntPtr OnLowLevelMouse(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            var info = Marshal.PtrToStructure<Win32Native.MSLLHOOKSTRUCT>(lParam);
            bool isPhysical = (info.flags & Win32Native.LLMHF_INJECTED) == 0;

            if (isPhysical && msg == Win32Native.WM_LBUTTONDOWN)
            {
                // 1. Optional Alt + Left Click on a message -> translate immediately
                if (_isTargetForeground
                    && _settings.AltClickReadMessages
                    && Win32Native.IsKeyDown(Win32Native.VK_MENU)
                    && !Win32Native.IsKeyDown(Win32Native.VK_CONTROL))
                {
                    if (Interlocked.CompareExchange(ref _isReadingMessage, 1, 0) == 0)
                    {
                        var pt = info.pt;
                        ThreadPool.QueueUserWorkItem(_ => MessageReadTriggeredAtPoint?.Invoke(pt));
                        return (IntPtr)1;
                    }
                }

                // 2. Track drag-selection start inside enabled apps (never interfere with normal clicks!)
                if (_isTargetForeground && _settings.SelectionPopupReadMessages)
                {
                    _mouseDownPt = info.pt;
                    _mouseDownTicks = Environment.TickCount64;
                    _trackingLeftDown = true;
                }
                else
                {
                    _trackingLeftDown = false;
                }

                // Let selection popup hide if user clicked outside its bounds
                var clickPt = info.pt;
                ThreadPool.QueueUserWorkItem(_ => PointerLeftDown?.Invoke(clickPt));
            }
            else if (isPhysical && msg == Win32Native.WM_LBUTTONUP && _trackingLeftDown)
            {
                _trackingLeftDown = false;
                if (_isTargetForeground && _settings.SelectionPopupReadMessages)
                {
                    var upPt = info.pt;
                    long now = Environment.TickCount64;
                    int dx = Math.Abs(upPt.X - _mouseDownPt.X);
                    int dy = Math.Abs(upPt.Y - _mouseDownPt.Y);

                    bool isHorizontalDragSelect = dx >= 20 && dy <= 180 && (now - _mouseDownTicks) < 4000;
                    bool isDoubleOrTripleClick = dx <= 5 && dy <= 5
                        && (now - _lastUpTicks) > 35 && (now - _lastUpTicks) <= 460
                        && Math.Abs(upPt.X - _lastUpPt.X) <= 6 && Math.Abs(upPt.Y - _lastUpPt.Y) <= 6;

                    _lastUpPt = upPt;
                    _lastUpTicks = now;

                    if (isHorizontalDragSelect || isDoubleOrTripleClick)
                    {
                        // Avoid triggering on top titlebars or right-edge scrollbars
                        var targetHwnd = LastTarget?.Hwnd ?? IntPtr.Zero;
                        bool insideContentArea = true;
                        if (targetHwnd != IntPtr.Zero && Win32Native.GetVisibleWindowRect(targetHwnd, out var rect))
                        {
                            if (_mouseDownPt.Y < rect.Top + 44 || _mouseDownPt.X > rect.Right - 22)
                                insideContentArea = false;
                        }

                        if (insideContentArea)
                        {
                            ThreadPool.QueueUserWorkItem(_ => SelectionGestureDetected?.Invoke(upPt));
                        }
                    }
                }
            }
        }

        return Win32Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    public void ReleaseAutoTranslateBusy() => Interlocked.Exchange(ref _isBusy, 0);
    public void ReleaseMessageReadBusy() => Interlocked.Exchange(ref _isReadingMessage, 0);

    /// <summary>
    /// Reads the message right under the mouse cursor:
    /// 1) Uses Windows UI Automation directly in browsers (Facebook Web / WhatsApp Web) with zero clicks.
    /// 2) Falls back to clean Triple-Click + Ctrl+C for GPU-rendered Discord Phoenix (Zed::Window),
    ///    preserving and restoring the user's clipboard immediately.
    /// </summary>
    public async Task<string?> ReadMessageAtPointAsync(Win32Native.POINT screenPt)
    {
        // Try UI Automation first on browsers / accessible apps (fast, zero clicks)
        if (!_isDiscordCurrentForeground)
        {
            var uiaText = await Task.Run(() => TryReadTextViaUia(screenPt));
            if (!string.IsNullOrWhiteSpace(uiaText) && uiaText.Length >= 2)
                return uiaText.Trim();
        }

        // Wait briefly for Alt key to be released if triggered via Alt+Click
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 420 &&
               (Win32Native.IsKeyDown(Win32Native.VK_MENU) ||
                Win32Native.IsKeyDown(Win32Native.VK_CONTROL) ||
                Win32Native.IsKeyDown(Win32Native.VK_SHIFT)))
        {
            await Task.Delay(18);
        }

        var prevClip = await CaptureClipboardSnapshotAsync();
        await ClearClipboardSafeAsync();

        // Select full message line/paragraph under cursor via Triple-Click and copy
        Win32Native.SetCursorPos(screenPt.X, screenPt.Y);
        await Task.Delay(15);
        Win32Native.SendTripleLeftClick();
        await Task.Delay(65);
        Win32Native.SendCtrlCombo(Win32Native.VK_C);
        await Task.Delay(80);

        string? copied = await GetClipboardTextSafeAsync();
        await RestoreClipboardSnapshotAsync(prevClip);
        return string.IsNullOrWhiteSpace(copied) ? null : copied.Trim();
    }

    private static string? TryReadTextViaUia(Win32Native.POINT pt)
    {
        try
        {
            var el = AutomationElement.FromPoint(new Point(pt.X, pt.Y));
            if (el == null) return null;

            // Check element name first (Text/Static elements in Chromium expose message text in Name)
            var name = el.Current.Name;
            var ct = el.Current.ControlType;
            if ((ct == ControlType.Text || ct == ControlType.Hyperlink || ct == ControlType.ListItem)
                && !string.IsNullOrWhiteSpace(name) && name.Length <= 2000)
            {
                return name;
            }

            if (el.TryGetCurrentPattern(ValuePattern.Pattern, out var vpObj) && vpObj is ValuePattern vp)
            {
                var v = vp.Current.Value;
                if (!string.IsNullOrWhiteSpace(v) && v.Length <= 2000)
                    return v;
            }
        }
        catch { }
        return null;
    }

    public async Task<(string? CutText, ClipboardSnapshot? PreviousClipboard)> CutCurrentInputAsync(IntPtr expectedHwnd = default)
    {
        if (expectedHwnd != IntPtr.Zero && Win32Native.GetForegroundWindow() != expectedHwnd)
            return (null, null);

        bool isBrowser = LastTarget?.IsBrowser == true;
        var prevClip = await CaptureClipboardSnapshotAsync();
        await ClearClipboardSafeAsync();

        await Task.Delay(15);
        if (expectedHwnd != IntPtr.Zero && Win32Native.GetForegroundWindow() != expectedHwnd)
        {
            await RestoreClipboardSnapshotAsync(prevClip);
            return (null, prevClip);
        }
        Win32Native.SendCtrlCombo(Win32Native.VK_A);
        await Task.Delay(isBrowser ? 40 : 30);
        Win32Native.SendCtrlCombo(Win32Native.VK_X);

        string? cut = await WaitForClipboardTextAsync();
        if (string.IsNullOrEmpty(cut))
            return (null, prevClip);

        return (cut, prevClip);
    }

    public async Task<string?> CopySelectionSafeAsync()
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 450 &&
               (Win32Native.IsKeyDown(Win32Native.VK_MENU) ||
                Win32Native.IsKeyDown(Win32Native.VK_CONTROL) ||
                Win32Native.IsKeyDown(Win32Native.VK_SHIFT)))
        {
            await Task.Delay(20);
        }

        var prevClip = await CaptureClipboardSnapshotAsync();
        await ClearClipboardSafeAsync();

        await Task.Delay(35);
        Win32Native.SendCtrlCombo(Win32Native.VK_C);

        string? copied = await WaitForClipboardTextAsync();
        await RestoreClipboardSnapshotAsync(prevClip);
        return copied;
    }

    public async Task<bool> PasteToTargetAsync(
        string text,
        bool pressEnter,
        bool focusTarget,
        ClipboardSnapshot? previousClipboardToRestore = null,
        bool preserveCurrentClipboard = true,
        IntPtr expectedHwnd = default)
    {
        var prevClip = previousClipboardToRestore;
        if (preserveCurrentClipboard && prevClip == null)
        {
            prevClip = await CaptureClipboardSnapshotAsync();
        }

        var target = FindBestTargetWindow();
        if (focusTarget)
        {
            if (target == null || target.Hwnd == IntPtr.Zero)
                return false;

            Win32Native.SetForegroundWindow(target.Hwnd);
            await Task.Delay(75);
        }
        else if (expectedHwnd != IntPtr.Zero && Win32Native.GetForegroundWindow() != expectedHwnd)
        {
            return false;
        }

        bool isBrowser = target?.IsBrowser == true;
        await SetClipboardTextPrivateAsync(text);
        await Task.Delay(25);
        if (!focusTarget && expectedHwnd != IntPtr.Zero && Win32Native.GetForegroundWindow() != expectedHwnd)
            return false;

        Win32Native.SendCtrlCombo(Win32Native.VK_V);
        await Task.Delay(isBrowser ? 75 : 45);

        if (pressEnter && (focusTarget || expectedHwnd == IntPtr.Zero || Win32Native.GetForegroundWindow() == expectedHwnd))
        {
            Win32Native.SendKey(Win32Native.VK_RETURN);
            await Task.Delay(60);
        }

        // Give slow chats time to paste before the previous clipboard comes back
        await Task.Delay(400);
        await RestoreClipboardSnapshotAsync(prevClip);
        return true;
    }

    public static void SendRawEnter() => Win32Native.SendKey(Win32Native.VK_RETURN);

    // Slow PCs and heavy chat pages can take a while to answer Ctrl+X / Ctrl+C.
    // A fixed short wait made the message go out untranslated.
    private static async Task<string?> WaitForClipboardTextAsync()
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 700)
        {
            await Task.Delay(25);
            var text = await GetClipboardTextSafeAsync();
            if (!string.IsNullOrEmpty(text)) return text;
        }
        return null;
    }

    public static Task<string?> GetClipboardTextSafeAsync()
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    if (Clipboard.ContainsText())
                        return Clipboard.GetText();
                    return null;
                }
                catch { Thread.Sleep(12); }
            }
            return null;
        }).Task;
    }

    public static Task ClearClipboardSafeAsync()
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            for (int i = 0; i < 6; i++)
            {
                try { Clipboard.Clear(); return; }
                catch { Thread.Sleep(12); }
            }
        }).Task;
    }

    public static Task SetClipboardTextSafeAsync(string text)
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            for (int i = 0; i < 6; i++)
            {
                try { Clipboard.SetText(text); return; }
                catch { Thread.Sleep(12); }
            }
        }).Task;
    }

    // Excludes temporary translation text from Windows Clipboard History (Win+V) and Cloud Sync.
    private static void SetDataObjectPrivateText(string text)
    {
        var dataObject = new DataObject();
        dataObject.SetData(DataFormats.UnicodeText, text);
        dataObject.SetData("ExcludeClipboardContentFromMonitorProcessing", 1);
        byte[] dwordZero = BitConverter.GetBytes(0);
        dataObject.SetData("CanIncludeInClipboardHistory", new System.IO.MemoryStream(dwordZero));
        dataObject.SetData("CanUploadToCloudClipboard", new System.IO.MemoryStream(dwordZero));
        Clipboard.SetDataObject(dataObject, copy: true);
    }

    public static Task<ClipboardSnapshot?> CaptureClipboardSnapshotAsync()
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    if (Clipboard.ContainsText())
                        return new ClipboardSnapshot(Clipboard.GetText(), null, null, false);
                    if (Clipboard.ContainsImage())
                    {
                        var img = Clipboard.GetImage();
                        if (img != null) img.Freeze();
                        return new ClipboardSnapshot(null, img, null, false);
                    }
                    if (Clipboard.ContainsFileDropList())
                        return new ClipboardSnapshot(null, null, Clipboard.GetFileDropList(), false);
                    return new ClipboardSnapshot(null, null, null, false);
                }
                catch { Thread.Sleep(12); }
            }
            return (ClipboardSnapshot?)null;
        }).Task;
    }

    public static Task SetClipboardTextPrivateAsync(string text)
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            for (int i = 0; i < 6; i++)
            {
                try { SetDataObjectPrivateText(text); return; }
                catch { Thread.Sleep(12); }
            }
        }).Task;
    }

    public static Task RestoreClipboardSnapshotAsync(ClipboardSnapshot? snapshot)
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    if (snapshot == null)
                        return;
                    if (!string.IsNullOrEmpty(snapshot.Text))
                        SetDataObjectPrivateText(snapshot.Text);
                    else if (snapshot.Image != null)
                        Clipboard.SetImage(snapshot.Image);
                    else if (snapshot.FileDropList != null && snapshot.FileDropList.Count > 0)
                        Clipboard.SetFileDropList(snapshot.FileDropList);
                    else
                        Clipboard.Clear();
                    return;
                }
                catch { Thread.Sleep(12); }
            }
        }).Task;
    }

    public static Task RestoreClipboardSafeAsync(string? prevClip)
    {
        return RestoreClipboardSnapshotAsync(new ClipboardSnapshot(prevClip, null, null, false));
    }

    public void Dispose()
    {
        _started = false;
        if (_kbHook != IntPtr.Zero)
        {
            Win32Native.UnhookWindowsHookEx(_kbHook);
            _kbHook = IntPtr.Zero;
        }
        if (_mouseHook != IntPtr.Zero)
        {
            Win32Native.UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }
        if (_fgHook != IntPtr.Zero)
        {
            Win32Native.UnhookWinEvent(_fgHook);
            _fgHook = IntPtr.Zero;
        }
    }
}
