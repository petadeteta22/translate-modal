using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace PetaTranslator.Services;

/// <summary>
/// Manages optional "Start with Windows" via the standard per-user HKCU Run registry key
/// (requires no admin privileges and creates zero files on C:).
/// </summary>
public static class StartupHelper
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "TranslateModalApp";
    private const string OptOutKeyPath = @"Software\TranslateModal";
    private const string OptOutValueName = "StartupOptOut";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var val = key?.GetValue(ValueName) as string;
            return !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public static bool IsOptedOut()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(OptOutKeyPath, writable: false);
            if (key == null) return false;
            var val = key.GetValue(OptOutValueName);
            return val is int i && i == 1;
        }
        catch
        {
            return false;
        }
    }

    public static bool SetEnabled(bool enable, bool startInBackground = true)
    {
        try
        {
            using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (runKey == null) return false;

            if (enable)
            {
                var exe = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
                if (string.IsNullOrWhiteSpace(exe)) return false;
                var value = startInBackground ? $"\"{exe}\" --background" : $"\"{exe}\"";
                runKey.SetValue(ValueName, value);

                using var optKey = Registry.CurrentUser.OpenSubKey(OptOutKeyPath, writable: true);
                optKey?.DeleteValue(OptOutValueName, throwOnMissingValue: false);
            }
            else
            {
                runKey.DeleteValue(ValueName, throwOnMissingValue: false);

                using var optKey = Registry.CurrentUser.CreateSubKey(OptOutKeyPath, writable: true);
                optKey?.SetValue(OptOutValueName, 1, RegistryValueKind.DWord);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
