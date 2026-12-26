using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PetaTranslator.Services;

public sealed record ProtectedText(string MaskedText, IReadOnlyList<string> Tokens);

/// <summary>
/// Protects Discord syntax (mentions, custom emojis, code blocks, URLs) and
/// normalizes common Brazilian Portuguese chat abbreviations before translation
/// so neural/MT engines produce natural, non-broken output.
/// </summary>
public static partial class TextPreprocessor
{
    // Match order matters: fenced code -> inline code -> Discord custom emoji/mentions/timestamps -> URLs -> :shortcodes:
    private static readonly Regex DiscordTokenRegex = new(
        @"```[\s\S]*?```|`[^`\r\n]+`|<a?:[a-zA-Z0-9_]+:\d+>|<[@#][!&]?\d+>|<t:\d+(?::[tTdDfFR])?>|@(?:everyone|here)\b|https?://[^\s<>]+|:[a-zA-Z0-9_]{2,32}:",
        RegexOptions.Compiled);

    private static readonly Regex OnlyNonTranslatableRegex = new(
        @"^\s*(?:```[\s\S]*?```|`[^`\r\n]+`|<a?:[a-zA-Z0-9_]+:\d+>|<[@#][!&]?\d+>|<t:\d+(?::[tTdDfFR])?>|@(?:everyone|here)|https?://[^\s<>]+|:[a-zA-Z0-9_]{2,32}:|[\p{P}\p{S}\d\s])+\s*$",
        RegexOptions.Compiled);

    // Unambiguous PT-BR chat slang & abbreviations (applied only when source is pt-BR)
    private static readonly (Regex Pattern, string Replacement)[] PtBrReplacements =
    {
        (Word("vcs"), "vocês"),
        (Word("vc"), "você"),
        (Word("pq"), "porque"),
        (Word("pk"), "porque"),
        (Word("tbm"), "também"),
        (Word("tmb"), "também"),
        (Word("tb"), "também"),
        (Word("blz"), "beleza"),
        (Word("vlw"), "valeu"),
        (Word("flw"), "falou"),
        (Word("pfvr"), "por favor"),
        (Word("pfv"), "por favor"),
        (Word("obgd"), "obrigado"),
        (Word("obg"), "obrigado"),
        (Word("qnd"), "quando"),
        (Word("qnts"), "quantos"),
        (Word("qnt"), "quanto"),
        (Word("tds"), "todos"),
        (Word("td"), "tudo"),
        (Word("hj"), "hoje"),
        (Word("dps"), "depois"),
        (Word("agr"), "agora"),
        (Word("dnv"), "de novo"),
        (Word("msm"), "mesmo"),
        (Word("ngm"), "ninguém"),
        (Word("nd"), "nada"),
        (Word("oq"), "o que"),
        (Word("cmg"), "comigo"),
        (Word("ctg"), "contigo"),
        (Word("ctz"), "certeza"),
        (Word("vdd"), "verdade"),
        (Word("sdds"), "saudades"),
        (Word("msg"), "mensagem"),
        (Word("pv"), "privado"),
        (Word("dm"), "privado"),
        (Word("tlgd"), "tá ligado"),
        (Word("tlg"), "tá ligado"),
        (Word("pprt"), "papo reto"),
        (Word("nmrl"), "na moral"),
        (Word("slk"), "nossa"),
        (Word("mds"), "meu Deus"),
        (Word("rlx"), "relaxa"),
        (Word("tmj"), "tamo junto"),
        (Word("pdc"), "pode crer"),
        (Word("mto"), "muito"),
        (Word("mta"), "muita"),
        (Word("mt"), "muito"),
        (Word("nn"), "não"),
        (new Regex(@"(?<=^|[\s,(¿¡])n(?=$|[\s,?.!])", RegexOptions.IgnoreCase | RegexOptions.Compiled), "não"),
        (new Regex(@"(?<=^|[\s,(¿¡])q(?=$|[\s,?.!])", RegexOptions.IgnoreCase | RegexOptions.Compiled), "que"),
        (Word("ta"), "tá"),
        (Word("to"), "tô"),
        (Word("eh"), "é"),
        (Word("ja"), "já"),
        (Word("so"), "só"),
        (Word("ent"), "então"),
        (Word("entao"), "então"),
        (Word("aki"), "aqui"),
        (Word("ai"), "aí"),
        (Word("cm"), "com"),
        (Word("bjs"), "beijos"),
        (Word("abs"), "abraços"),
        (new Regex(@"(?<!\w)k{2,}(?!\w)", RegexOptions.IgnoreCase | RegexOptions.Compiled), "haha"),
        (new Regex(@"(?<!\w)rs{2,}(?!\w)", RegexOptions.IgnoreCase | RegexOptions.Compiled), "haha"),
    };

    private static Regex Word(string w) =>
        new($@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(w)}(?![\p{{L}}\p{{N}}_])",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool ShouldSkipAutoTranslate(string text, bool skipSlashAndUrls)
    {
        if (string.IsNullOrWhiteSpace(text))
            return true;

        var trimmed = text.Trim();
        if (skipSlashAndUrls && trimmed.StartsWith('/'))
            return true;

        if (skipSlashAndUrls && OnlyNonTranslatableRegex.IsMatch(trimmed))
            return true;

        return false;
    }

    public static ProtectedText ProtectDiscordTokens(string text)
    {
        var tokens = new List<string>();
        var masked = DiscordTokenRegex.Replace(text, m =>
        {
            var idx = tokens.Count;
            tokens.Add(m.Value);
            return $"__T{idx}__";
        });
        return new ProtectedText(masked, tokens);
    }

    public static string RestoreDiscordTokens(string translated, IReadOnlyList<string> tokens)
    {
        if (tokens.Count == 0 || string.IsNullOrEmpty(translated))
            return translated;

        var result = translated;
        for (int i = 0; i < tokens.Count; i++)
        {
            // Match __T0__, __t0__, or minor spacing artifacts from LLMs
            var pattern = $@"_\s*_\s*[Tt]\s*{i}\s*_\s*_";
            result = Regex.Replace(result, pattern, _ => tokens[i]);
        }
        return result;
    }

    public static string NormalizePtBrChat(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var result = text;
        foreach (var (pattern, replacement) in PtBrReplacements)
        {
            result = pattern.Replace(result, m => PreserveInitialCase(m.Value, replacement));
        }
        return result;
    }

    private static string PreserveInitialCase(string original, string replacement)
    {
        if (string.IsNullOrEmpty(original) || string.IsNullOrEmpty(replacement))
            return replacement;

        if (char.IsUpper(original[0]) && original.Length > 1 && char.IsLower(original[1]))
            return char.ToUpper(replacement[0]) + replacement[1..];

        return replacement;
    }
}
