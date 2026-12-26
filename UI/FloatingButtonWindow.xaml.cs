using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using PetaTranslator.Models;
using PetaTranslator.Services;

namespace PetaTranslator.UI;

public partial class FloatingButtonWindow : Window
{
    private readonly AppSettings _settings;
    private readonly DiscordBridge _bridge;
    private readonly DispatcherTimer _followTimer;
    private readonly DispatcherTimer _toastTimer;

    private bool _isDragging;
    private bool _didMove;
    private bool _isHover;
    private Point _dragStartScreen;
    private double _dragStartLeft;
    private double _dragStartTop;
    private TargetWindowMatch? _currentMatch;

    public event Action? OpenModalRequested;
    public event Action? ToggleAutoTranslateRequested;

    public FloatingButtonWindow(AppSettings settings, DiscordBridge bridge)
    {
        InitializeComponent();
        _settings = settings;
        _bridge = bridge;

        _followTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _followTimer.Tick += (_, _) => SyncPositionWithTarget();
        _followTimer.Start();

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            ToastPill.Visibility = Visibility.Collapsed;
            SyncPositionWithTarget();
        };

        RefreshVisual();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        var ex = Win32Native.GetWindowLongPtr(hwnd, Win32Native.GWL_EXSTYLE).ToInt64();
        ex |= Win32Native.WS_EX_NOACTIVATE | Win32Native.WS_EX_TOOLWINDOW;
        Win32Native.SetWindowLongPtr(hwnd, Win32Native.GWL_EXSTYLE, new IntPtr(ex));
    }

    public void ApplyPresetPosition(string preset)
    {
        var match = _currentMatch ?? _bridge.FindBestTargetWindow();
        var profile = match?.ProfileKey ?? "discord";

        switch (preset)
        {
            case "chat_no_sidebar":
                _settings.SetFloatingOffset(profile, 152, 22);
                break;
            case "chat_with_sidebar":
                _settings.SetFloatingOffset(profile, 492, 22);
                break;
            case "bottom_right":
                _settings.SetFloatingOffset(profile, 16, 16);
                break;
        }
        SyncPositionWithTarget();
    }

    public void RefreshVisual()
    {
        var src = LanguageCatalog.Find(_settings.SourceLang, allowAuto: true).ShortTag;
        var tgt = LanguageCatalog.Find(_settings.TargetLang, allowAuto: false).ShortTag;
        var nativeTag = L.NativeShortTag(_settings.NativeLanguage);
        bool isPausedHere = _bridge.PausedForCurrentChat;
        var autoText = !_settings.AutoTranslateOnSend
            ? L.T("state.off")
            : (isPausedHere ? L.T("state.paused") : L.T("state.on"));

        var chatLabel = _currentMatch?.ConversationLabel ?? "Chat";
        LangBadgeText.Text = isPausedHere ? nativeTag : tgt;

        IconButtonBorder.ToolTip = L.F("float.tip", src, isPausedHere ? nativeTag : tgt, chatLabel, autoText);

        bool useChibi = _settings.UseChibiOnFloatingButton;
        ChibiIconImg.Visibility = useChibi ? Visibility.Visible : Visibility.Collapsed;
        TranslateSvgBox.Visibility = useChibi ? Visibility.Collapsed : Visibility.Visible;

        if (_settings.AutoTranslateOnSend && !isPausedHere)
        {
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(0x23, 0xA5, 0x5A));
            TranslateSvgPath.Fill = new SolidColorBrush(Color.FromRgb(0x23, 0xA5, 0x5A));
            LangBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(0xA3, 0xE4, 0xBD));
            IconButtonBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0x23, 0xA5, 0x5A));
            IconButtonBorder.Background = new SolidColorBrush(_isHover ? Color.FromArgb(0xEB, 0x1E, 0x35, 0x28) : Color.FromArgb(0xD4, 0x18, 0x28, 0x1F));
        }
        else
        {
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(0x72, 0x76, 0x7D));
            TranslateSvgPath.Fill = new SolidColorBrush(_isHover ? Colors.White : Color.FromRgb(0xB5, 0xBA, 0xC1));
            LangBadgeText.Foreground = new SolidColorBrush(_isHover ? Colors.White : Color.FromRgb(0x94, 0x9B, 0xA4));
            IconButtonBorder.BorderBrush = new SolidColorBrush(_isHover ? Color.FromRgb(0x4E, 0x50, 0x58) : Color.FromRgb(0x35, 0x37, 0x3C));
            IconButtonBorder.Background = new SolidColorBrush(_isHover ? Color.FromArgb(0xEB, 0x2F, 0x31, 0x37) : Color.FromArgb(0xCC, 0x1E, 0x1F, 0x22));
        }
    }

    public void ShowStatusToast(string text, bool isError = false, int durationMs = 1600)
    {
        Dispatcher.Invoke(() =>
        {
            ToastText.Text = text;
            ToastPill.BorderBrush = new SolidColorBrush(isError
                ? Color.FromRgb(0xF2, 0x3F, 0x43)
                : (_settings.AutoTranslateOnSend ? Color.FromRgb(0x23, 0xA5, 0x5A) : Color.FromRgb(0x4E, 0x50, 0x58)));
            ToastText.Foreground = new SolidColorBrush(isError ? Color.FromRgb(0xFF, 0xA8, 0xAA) : Color.FromRgb(0xDB, 0xDE, 0xE1));
            ToastPill.Visibility = Visibility.Visible;

            if (_settings.ShowFloatingButton && !IsVisible)
            {
                SyncPositionWithTarget();
            }
            else if (IsVisible)
            {
                UpdateLayout();
                PositionWindowOnMatch(_currentMatch);
            }

            _toastTimer.Stop();
            if (durationMs > 0)
            {
                _toastTimer.Interval = TimeSpan.FromMilliseconds(durationMs);
                _toastTimer.Start();
            }
        });
    }

    public void SyncPositionWithTarget()
    {
        var liveMatch = _bridge.RefreshForegroundState();

        if (!_settings.ShowFloatingButton)
        {
            if (IsVisible) Hide();
            return;
        }

        if (_isDragging) return;

        var fg = Win32Native.GetForegroundWindow();
        TargetWindowMatch? match = liveMatch;
        if (match == null && _bridge.IsOwnWindow(fg))
        {
            match = _bridge.FindBestTargetWindow();
        }

        if (match == null || !Win32Native.IsWindow(match.Hwnd) || Win32Native.IsIconic(match.Hwnd))
        {
            if (IsVisible) Hide();
            return;
        }

        bool profileChanged = _currentMatch?.ProfileKey != match.ProfileKey
            || _currentMatch?.ConversationKey != match.ConversationKey;
        _currentMatch = match;
        if (profileChanged) RefreshVisual();

        PositionWindowOnMatch(match);
        if (!IsVisible) Show();
    }

    private void PositionWindowOnMatch(TargetWindowMatch? match)
    {
        if (match == null || !Win32Native.GetVisibleWindowRect(match.Hwnd, out var rect) || rect.Width < 200 || rect.Height < 200)
            return;

        double scale = GetDpiScale(match.Hwnd);
        double dRight = rect.Right / scale;
        double dBottom = rect.Bottom / scale;
        double dLeft = rect.Left / scale;
        double dTop = rect.Top / scale;

        var offset = _settings.GetFloatingOffset(match.ProfileKey);

        double w = ActualWidth > 10 ? ActualWidth : 30;
        double h = ActualHeight > 10 ? ActualHeight : 30;

        double targetLeft = Math.Clamp(dRight - w - offset.Right, dLeft + 4, dRight - w - 4);
        double targetTop = Math.Clamp(dBottom - h - offset.Bottom, dTop + 4, dBottom - h - 4);

        if (Math.Abs(Left - targetLeft) > 1.0) Left = targetLeft;
        if (Math.Abs(Top - targetTop) > 1.0) Top = targetTop;
    }

    private static double GetDpiScale(IntPtr hwnd)
    {
        try
        {
            uint dpi = Win32Native.GetDpiForWindow(hwnd);
            if (dpi >= 96) return dpi / 96.0;
        }
        catch { }
        return 1.0;
    }

    private void Btn_MouseEnter(object sender, MouseEventArgs e) { _isHover = true; RefreshVisual(); }
    private void Btn_MouseLeave(object sender, MouseEventArgs e) { _isHover = false; RefreshVisual(); }

    private void Btn_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDragging = true;
        _didMove = false;
        _dragStartScreen = PointToScreen(e.GetPosition(this));
        _dragStartLeft = Left;
        _dragStartTop = Top;
        IconButtonBorder.CaptureMouse();
        e.Handled = true;
    }

    private void Btn_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging) return;
        var now = PointToScreen(e.GetPosition(this));
        double scale = GetDpiScale(new WindowInteropHelper(this).Handle);
        double dx = (now.X - _dragStartScreen.X) / scale;
        double dy = (now.Y - _dragStartScreen.Y) / scale;

        if (Math.Abs(dx) > 3 || Math.Abs(dy) > 3)
            _didMove = true;

        if (_didMove)
        {
            Left = _dragStartLeft + dx;
            Top = _dragStartTop + dy;
        }
    }

    private void Btn_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        IconButtonBorder.ReleaseMouseCapture();

        if (_didMove)
        {
            var match = _currentMatch ?? _bridge.FindBestTargetWindow();
            if (match != null && Win32Native.GetVisibleWindowRect(match.Hwnd, out var rect))
            {
                double scale = GetDpiScale(match.Hwnd);
                double dRight = rect.Right / scale;
                double dBottom = rect.Bottom / scale;
                _settings.SetFloatingOffset(
                    match.ProfileKey,
                    dRight - (Left + ActualWidth),
                    dBottom - (Top + ActualHeight));
            }
        }
        else
        {
            OpenModalRequested?.Invoke();
        }
        e.Handled = true;
    }

    private void Btn_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        ToggleAutoTranslateRequested?.Invoke();
        e.Handled = true;
    }
}
