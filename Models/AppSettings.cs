using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PetaTranslator.Models;

public enum TranslationEngine
{
    LaraAi = 0,
    PollinationsLlm = 1,
    GoogleEnhanced = 2,
    CustomOpenAiCompatible = 3,
    GeminiApi = 4
}

public enum TranslationTone
{
    FluidChat = 0,
    GamerCasual = 1,
    Faithful = 2,
    Creative = 3,
    Formal = 4
}

public sealed class FloatingOffset
{
    public double Right { get; set; } = 132;
    public double Bottom { get; set; } = 28;
}

public sealed class AppSettings
{
    public bool FirstRunCompleted { get; set; } = false;
    public string NativeLanguage { get; set; } = "pt-BR";
    public string UiLanguage { get; set; } = "pt-BR";
    public string SourceLang { get; set; } = "pt-BR";
    public string TargetLang { get; set; } = "es-419";
    public string ReceiveTargetLang { get; set; } = "pt-BR";
    public TranslationEngine Engine { get; set; } = TranslationEngine.LaraAi;
    public TranslationTone Tone { get; set; } = TranslationTone.FluidChat;

    public void ApplyNativeLanguage(string nativeCode)
    {
        NativeLanguage = nativeCode;
        UiLanguage = nativeCode;
        SourceLang = nativeCode;
        ReceiveTargetLang = nativeCode;

        var baseLang = nativeCode.Split('-')[0].ToLowerInvariant();
        if (TargetLang.Split('-')[0].Equals(baseLang, StringComparison.OrdinalIgnoreCase))
        {
            TargetLang = baseLang switch
            {
                "pt" => "es-419",
                "en" => "es-419",
                "es" => "en-US",
                "tr" => "en-US",
                _ => "en-US"
            };
        }

        QuickLanguages = baseLang switch
        {
            "pt" => new() { "es-419", "en-US", "tr-TR", "es-ES", "zh-CN" },
            "tr" => new() { "en-US", "pt-BR", "es-419", "de-DE", "ru-RU" },
            "es" => new() { "en-US", "pt-BR", "tr-TR", "fr-FR", "zh-CN" },
            "en" => new() { "es-419", "pt-BR", "tr-TR", "ja-JP", "zh-CN" },
            _ => new() { "en-US", "es-419", "pt-BR", "tr-TR" }
        };
    }

    public static bool IsSameBaseLanguage(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
        return a.Split('-', '_')[0].Equals(b.Split('-', '_')[0], StringComparison.OrdinalIgnoreCase);
    }

    public bool AutoTranslateOnSend { get; set; } = false;
    public bool AutoMatchConversationLanguage { get; set; } = true;
    public bool StartWithWindows { get; set; } = true;
    public bool CompactMode { get; set; } = false;
    public bool SelectionPopupReadMessages { get; set; } = true;
    public bool AltClickReadMessages { get; set; } = true;
    public bool ShowOnboardingTip { get; set; } = true;
    public bool HideNoticeShown { get; set; } = false;
    public bool NormalizeBrazilianSlang { get; set; } = true;
    public bool SkipSlashCommandsAndUrls { get; set; } = true;
    public bool ShowFloatingButton { get; set; } = true;
    public bool UseChibiOnFloatingButton { get; set; } = false;
    public bool LivePreviewInModal { get; set; } = true;

    // Local per-conversation language memory (key = normalized chat title, value = target lang code or "off" for PT/native chat)
    public Dictionary<string, string> ConversationLanguages { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // Multi-app activation presets
    public bool EnableInDiscord { get; set; } = true;
    public bool EnableInFacebookWeb { get; set; } = true;
    public bool EnableInWhatsApp { get; set; } = true;
    public bool EnableInSocialWeb { get; set; } = false;   // Instagram, X/Twitter, Twitch, YouTube, Reddit
    public bool EnableInAllBrowsers { get; set; } = false; // Any browser tab
    public string CustomAppFilters { get; set; } = "";     // Comma-separated process names or window title keywords

    // Per-app floating corner indicator offset (relative to each app window's visible bottom-right corner)
    public Dictionary<string, FloatingOffset> FloatingPositions { get; set; } = new()
    {
        ["discord"] = new FloatingOffset { Right = 16, Bottom = 16 },
        ["facebook"] = new FloatingOffset { Right = 16, Bottom = 16 },
        ["whatsapp"] = new FloatingOffset { Right = 16, Bottom = 16 },
        ["browser"] = new FloatingOffset { Right = 16, Bottom = 16 },
        ["custom"] = new FloatingOffset { Right = 16, Bottom = 16 }
    };

    // Favorite quick-switch target language chips
    public List<string> QuickLanguages { get; set; } = new() { "es-419", "en-US", "tr-TR", "es-ES", "zh-CN" };

    // Optional free-tier user API settings (Groq / OpenRouter / Ollama / Gemini)
    public string CustomApiBaseUrl { get; set; } = "https://api.groq.com/openai/v1";
    public string CustomApiModel { get; set; } = "llama-3.3-70b-versatile";
    public string CustomApiKey { get; set; } = "";
    public string GeminiApiKey { get; set; } = "";
    public string GeminiModel { get; set; } = "gemini-2.5-flash-lite";

    public FloatingOffset GetFloatingOffset(string profileKey)
    {
        if (FloatingPositions.TryGetValue(profileKey, out var pos))
            return pos;
        return new FloatingOffset { Right = 90, Bottom = 30 };
    }

    public void SetFloatingOffset(string profileKey, double right, double bottom)
    {
        FloatingPositions[profileKey] = new FloatingOffset
        {
            Right = Math.Max(6, Math.Round(right, 1)),
            Bottom = Math.Max(6, Math.Round(bottom, 1))
        };
        Save();
    }

    public static readonly string SettingsPath = ResolveSettingsPath();

    // Next to the .exe when possible; if that folder is read-only, in the user's local app data.
    private static string ResolveSettingsPath()
    {
        var beside = Path.Combine(AppContext.BaseDirectory, "settings.json");
        try
        {
            using var probe = new FileStream(beside + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            return beside;
        }
        catch
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TranslateModal", "settings.json");
        }
    }

    /// <summary>True when the .exe was opened from inside the ZIP (it then runs from a temp folder that is wiped).</summary>
    public static bool IsRunningFromInsideZip(string exeFolder, string tempFolder)
    {
        if (!exeFolder.StartsWith(tempFolder, StringComparison.OrdinalIgnoreCase)) return false;
        var rest = exeFolder[tempFolder.Length..];
        return rest.Contains(".zip", StringComparison.OrdinalIgnoreCase)
            || rest.Contains("7zO", StringComparison.Ordinal)
            || rest.Contains("Rar$", StringComparison.OrdinalIgnoreCase);
    }

    // Before the user picks a language, follow the language of Windows.
    private static string WindowsUiLanguage() => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
    {
        "pt" => "pt-BR",
        "tr" => "tr-TR",
        "es" => "es-419",
        _ => "en-US"
    };

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOpts);
                if (loaded != null)
                {
                    using (var doc = JsonDocument.Parse(json))
                    {
                        if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                            !doc.RootElement.TryGetProperty(nameof(UiLanguage), out _))
                        {
                            var winLang = WindowsUiLanguage();
                            loaded.UiLanguage = winLang;
                            loaded.NativeLanguage = winLang;
                            loaded.SourceLang = winLang;
                            loaded.ReceiveTargetLang = winLang;
                        }
                    }
                    if (loaded.QuickLanguages == null || loaded.QuickLanguages.Count == 0)
                        loaded.QuickLanguages = new() { "es-419", "en-US", "tr-TR", "es-ES", "zh-CN" };
                    loaded.FloatingPositions ??= new();
                    loaded.FloatingPositions.TryAdd("discord", new FloatingOffset { Right = 134, Bottom = 24 });
                    loaded.FloatingPositions.TryAdd("facebook", new FloatingOffset { Right = 92, Bottom = 28 });
                    loaded.FloatingPositions.TryAdd("whatsapp", new FloatingOffset { Right = 96, Bottom = 24 });
                    loaded.FloatingPositions.TryAdd("browser", new FloatingOffset { Right = 48, Bottom = 36 });
                    loaded.FloatingPositions.TryAdd("custom", new FloatingOffset { Right = 48, Bottom = 36 });
                    loaded.ConversationLanguages = loaded.ConversationLanguages != null
                        ? new Dictionary<string, string>(loaded.ConversationLanguages, StringComparer.OrdinalIgnoreCase)
                        : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    return loaded;
                }
            }
        }
        catch { }
        return new AppSettings { UiLanguage = WindowsUiLanguage() };
    }

    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(this, JsonOpts);
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, json);
        }
        catch { }
    }
}
