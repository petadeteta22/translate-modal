using System;
using System.Collections.Generic;
using System.Linq;
using PetaTranslator.Services;

namespace PetaTranslator.Models;

public sealed record LanguageOption(
    string Code,
    string NativeRegionSuffix,
    string ShortTag,
    string GoogleCode,
    string EnglishName)
{
    public string DisplayName
    {
        get
        {
            if (Code == "auto") return "Auto";
            var baseName = L.FormatLanguageName(Code);
            return string.IsNullOrEmpty(NativeRegionSuffix) ? baseName : $"{baseName} ({NativeRegionSuffix})";
        }
    }

    public override string ToString() => $"{ShortTag}  {DisplayName}";
}

public static class LanguageCatalog
{
    public static readonly IReadOnlyList<LanguageOption> SourceLanguages = new List<LanguageOption>
    {
        new("pt-BR", "BR",    "PT-BR", "pt",    "Brazilian Portuguese"),
        new("en-US", "US",    "EN",    "en",    "English"),
        new("es-419","LATAM", "ES-LA", "es",    "Latin American Spanish"),
        new("es-ES", "ES",    "ES-ES", "es",    "European Spanish"),
        new("tr-TR", "",      "TR",    "tr",    "Turkish"),
        new("zh-CN", "",      "ZH",    "zh-CN", "Simplified Chinese"),
        new("ja-JP", "",      "JA",    "ja",    "Japanese"),
        new("ko-KR", "",      "KO",    "ko",    "Korean"),
        new("ru-RU", "",      "RU",    "ru",    "Russian"),
        new("fr-FR", "",      "FR",    "fr",    "French"),
        new("de-DE", "",      "DE",    "de",    "German"),
        new("it-IT", "",      "IT",    "it",    "Italian"),
        new("pl-PL", "",      "PL",    "pl",    "Polish"),
        new("id-ID", "",      "ID",    "id",    "Indonesian"),
        new("ar-SA", "",      "AR",    "ar",    "Arabic"),
        new("auto",  "",      "AUTO",  "auto",  "Auto-detect"),
    };

    public static readonly IReadOnlyList<LanguageOption> TargetLanguages =
        SourceLanguages.Where(l => l.Code != "auto").ToList();

    public static IReadOnlyList<LanguageOption> GetTargetLanguagesExcluding(string nativeCode)
    {
        var baseLang = nativeCode.Split('-')[0];
        return TargetLanguages
            .Where(l => !l.Code.Split('-')[0].Equals(baseLang, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public static LanguageOption Find(string code, bool allowAuto = false)
    {
        var list = allowAuto ? SourceLanguages : TargetLanguages;
        return list.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
            ?? list[0];
    }

    public static LanguageOption? MatchDetectedLanguage(string? detectedCode)
    {
        if (string.IsNullOrWhiteSpace(detectedCode))
            return null;

        var clean = detectedCode.Trim();
        var exact = TargetLanguages.FirstOrDefault(l => l.Code.Equals(clean, StringComparison.OrdinalIgnoreCase));
        if (exact != null) return exact;

        var prefix = clean.Split('-', '_')[0].ToLowerInvariant();
        return prefix switch
        {
            "es" => Find("es-419"),
            "en" => Find("en-US"),
            "pt" => Find("pt-BR"),
            "tr" => Find("tr-TR"),
            "zh" => Find("zh-CN"),
            "ja" => Find("ja-JP"),
            "ko" => Find("ko-KR"),
            "ru" => Find("ru-RU"),
            "fr" => Find("fr-FR"),
            "de" => Find("de-DE"),
            "it" => Find("it-IT"),
            "pl" => Find("pl-PL"),
            "id" => Find("id-ID"),
            "ar" => Find("ar-SA"),
            _ => null
        };
    }
}
