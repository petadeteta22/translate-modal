using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using PetaTranslator.Services;

namespace PetaTranslator.UI;

/// <summary>
/// Tiny non-focus-stealing "Traduzir" pill that pops beside the cursor right after
/// selecting text in Discord, Facebook Web, WhatsApp, etc. Clicking it translates the
/// selected text immediately without touching the clipboard unless clicked.
/// </summary>
public partial class SelectionPopupWindow : Window
{
    private readonly DispatcherTimer _autoHideTimer;
    private Win32Native.POINT _anchorScreenPt;

    public event Action<Win32Native.POINT>? TranslateClicked;

    public SelectionPopupWindow()
    {
        InitializeComponent();
        _autoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.2) };
        _autoHideTimer.Tick += (_, _) =>
        {
            _autoHideTimer.Stop();
            Hide();
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        var ex = Win32Native.GetWindowLongPtr(hwnd, Win32Native.GWL_EXSTYLE).ToInt64();
        ex |= Win32Native.WS_EX_NOACTIVATE | Win32Native.WS_EX_TOOLWINDOW;
        Win32Native.SetWindowLongPtr(hwnd, Win32Native.GWL_EXSTYLE, new IntPtr(ex));
    }

    public void ShowNear(Win32Native.POINT screenPt)
    {
        _anchorScreenPt = screenPt;
        TranslateBtnLabel.Text = L.T("sel.translate");
        Pill.ToolTip = L.T("sel.tip");

        double scale = 1.0;
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                uint dpi = Win32Native.GetDpiForWindow(hwnd);
                if (dpi >= 96) scale = dpi / 96.0;
            }
        }
        catch { }

        var wa = SystemParameters.WorkArea;
        double w = ActualWidth > 20 ? ActualWidth : 92;
        double h = ActualHeight > 15 ? ActualHeight : 34;

        double x = screenPt.X / scale + 10;
        double y = screenPt.Y / scale - h - 8;
        if (y < wa.Top + 6)
            y = screenPt.Y / scale + 14;

        Left = Math.Clamp(x, wa.Left + 6, wa.Right - w - 6);
        Top = Math.Clamp(y, wa.Top + 6, wa.Bottom - h - 6);

        Show();
        _autoHideTimer.Stop();
        _autoHideTimer.Start();
    }

    public void HideIfClickOutside(Win32Native.POINT screenPt)
    {
        if (!IsVisible) return;

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero && Win32Native.GetWindowRect(hwnd, out var rect))
        {
            if (screenPt.X >= rect.Left - 2 && screenPt.X <= rect.Right + 2 &&
                screenPt.Y >= rect.Top - 2 && screenPt.Y <= rect.Bottom + 2)
            {
                return; // User is clicking on our own "Traduzir" pill!
            }
        }

        _autoHideTimer.Stop();
        Hide();
    }

    private void Pill_MouseEnter(object sender, MouseEventArgs e)
    {
        Pill.Background = new SolidColorBrush(Color.FromRgb(0x58, 0x65, 0xF2));
        _autoHideTimer.Stop();
    }

    private void Pill_MouseLeave(object sender, MouseEventArgs e)
    {
        Pill.Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x1E, 0x1F, 0x22));
        _autoHideTimer.Start();
    }

    private void Pill_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _autoHideTimer.Stop();
        Hide();
        TranslateClicked?.Invoke(_anchorScreenPt);
        e.Handled = true;
    }
}
