using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using PetaTranslator.Services;

namespace PetaTranslator.UI;

public partial class ReceiveToastWindow : Window
{
    private readonly DispatcherTimer _autoHideTimer;
    private string _currentTranslation = "";

    public ReceiveToastWindow()
    {
        InitializeComponent();
        _autoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(14) };
        _autoHideTimer.Tick += (_, _) =>
        {
            _autoHideTimer.Stop();
            Hide();
        };
    }

    public void ShowLoadingAt(Win32Native.POINT? screenPt)
    {
        _autoHideTimer.Stop();
        _currentTranslation = "";
        TranslatedTextBlock.Text = L.T("recv.loading");
        TranslatedTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0x9B, 0xA4));
        MetaText.Text = L.T("recv.reading");
        CopyLink.Text = L.T("recv.copy");
        DismissLink.Text = L.T("recv.dismiss");
        FooterRow.Visibility = Visibility.Collapsed;

        PositionNearPoint(screenPt);
        Show();
    }

    public void ShowResultAt(string translated, string? detectedLang, long elapsedMs, Win32Native.POINT? screenPt, string? switchedToLangLabel = null)
    {
        _currentTranslation = translated;
        TranslatedTextBlock.Text = translated;
        TranslatedTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(0xDB, 0xDE, 0xE1));
        CopySep.Visibility = Visibility.Visible;
        CopyLink.Visibility = Visibility.Visible;
        CopyLink.Text = L.T("recv.copy");
        DismissLink.Text = L.T("recv.dismiss");

        var langLabel = L.FormatLanguageName(detectedLang);
        var baseMeta = string.IsNullOrEmpty(langLabel)
            ? L.T("recv.generic")
            : L.F("recv.from", langLabel);
        MetaText.Text = string.IsNullOrEmpty(switchedToLangLabel)
            ? $"({baseMeta})"
            : $"({baseMeta} • {L.F("recv.reply_to", switchedToLangLabel)})";
        FooterRow.Visibility = Visibility.Visible;

        UpdateLayout();
        PositionNearPoint(screenPt);
        Show();
        Activate();

        _autoHideTimer.Stop();
        _autoHideTimer.Interval = TimeSpan.FromSeconds(14);
        _autoHideTimer.Start();
    }

    public void ShowErrorAt(string errorMsg, Win32Native.POINT? screenPt)
    {
        _currentTranslation = "";
        TranslatedTextBlock.Text = errorMsg;
        TranslatedTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(0xF2, 0x8B, 0x82));
        MetaText.Text = L.T("recv.fail");
        CopySep.Visibility = Visibility.Collapsed;
        CopyLink.Visibility = Visibility.Collapsed;
        CopyLink.Text = L.T("recv.copy");
        DismissLink.Text = L.T("recv.dismiss");
        FooterRow.Visibility = Visibility.Visible;

        UpdateLayout();
        PositionNearPoint(screenPt);
        Show();
        _autoHideTimer.Stop();
        _autoHideTimer.Interval = TimeSpan.FromSeconds(8);
        _autoHideTimer.Start();
    }

    private void PositionNearPoint(Win32Native.POINT? screenPt)
    {
        var wa = SystemParameters.WorkArea;
        if (screenPt == null)
        {
            Left = wa.Right - Math.Max(ActualWidth, 340) - 24;
            Top = wa.Bottom - Math.Max(ActualHeight, 90) - 24;
            return;
        }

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

        double x = screenPt.Value.X / scale - 24;
        double y = screenPt.Value.Y / scale + 16;

        double w = ActualWidth > 40 ? ActualWidth : 360;
        double h = ActualHeight > 20 ? ActualHeight : 76;

        Left = Math.Clamp(x, wa.Left + 8, wa.Right - w - 8);
        Top = Math.Clamp(y, wa.Top + 8, wa.Bottom - h - 8);
    }

    private void Copy_Click(object sender, MouseButtonEventArgs e)
    {
        try
        {
            if (!string.IsNullOrEmpty(_currentTranslation))
                Clipboard.SetText(_currentTranslation);
        }
        catch { }
        Hide();
    }

    private void Close_Click(object sender, MouseButtonEventArgs e) => Hide();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
        }
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        if (IsVisible) Hide();
    }
}
