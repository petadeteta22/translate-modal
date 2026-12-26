using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using PetaTranslator.Models;

namespace PetaTranslator.Services;

public sealed record TranslationResult(
    string TranslatedText,
    string EngineUsed,
    long ElapsedMs,
    string? DetectedSource = null,
    bool UsedFallback = false);

public enum FailureKind { Offline, Busy, Slow, Other }

public sealed class TranslationFailedException : Exception
{
    public FailureKind Kind { get; }

    public TranslationFailedException(Exception cause) : base(cause.Message, cause) => Kind = Classify(cause);

    public static FailureKind Classify(Exception ex) => ex switch
    {
        TranslationFailedException t => t.Kind,
        OperationCanceledException => FailureKind.Slow,
        HttpRequestException h when h.InnerException is SocketException
            || h.HttpRequestError is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError
                or HttpRequestError.ProxyTunnelError => FailureKind.Offline,
        _ when ex.Message.Contains("429") => FailureKind.Busy,
        _ => FailureKind.Other
    };
}

public sealed class TranslationService
{
    private readonly HttpClient _http;
    private readonly ConcurrentDictionary<string, TranslationResult> _cache = new();
    private DateTime _laraCooldownUntilUtc = DateTime.MinValue;
    private DateTime _googleCooldownUntilUtc = DateTime.MinValue;
    private DateTime _myMemoryCooldownUntilUtc = DateTime.MinValue;

    public TranslationService()
    {
        _http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(12)
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/134.0.0.0 Safari/537.36");
    }

    public async Task<TranslationResult> TranslateAsync(
        string rawText,
        string sourceCode,
        string targetCode,
        AppSettings settings,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawText))
            return new TranslationResult(string.Empty, "—", 0);

        // Never waste a request translating native -> native (e.g. pt-BR -> pt-BR, tr-TR -> tr-TR)
        if (!sourceCode.Equals("auto", StringComparison.OrdinalIgnoreCase) &&
            AppSettings.IsSameBaseLanguage(sourceCode, targetCode))
        {
            return new TranslationResult(rawText, "direct", 0, sourceCode);
        }

        var protectedData = TextPreprocessor.ProtectDiscordTokens(rawText);
        var preparedText = protectedData.MaskedText;

        bool isPtBrSource = sourceCode.Equals("pt-BR", StringComparison.OrdinalIgnoreCase);
        if (settings.NormalizeBrazilianSlang && isPtBrSource)
        {
            preparedText = TextPreprocessor.NormalizePtBrChat(preparedText);
        }

        var cacheKey = $"{settings.Engine}|{settings.Tone}|{sourceCode}|{targetCode}|{preparedText}";
        if (_cache.TryGetValue(cacheKey, out var cached))
        {
            var restoredCached = TextPreprocessor.RestoreDiscordTokens(cached.TranslatedText, protectedData.Tokens);
            return cached with { TranslatedText = restoredCached, ElapsedMs = 0 };
        }

        var sw = Stopwatch.StartNew();
        TranslationResult? result = null;
        Exception? primaryError = null;

        try
        {
            var effectiveEngine = settings.Engine;
            if (effectiveEngine == TranslationEngine.LaraAi && DateTime.UtcNow < _laraCooldownUntilUtc)
            {
                // Lara is temporarily rate-limited for this IP; skip directly to fast fallback without stalling
                effectiveEngine = TranslationEngine.GoogleEnhanced;
            }

            if (effectiveEngine == TranslationEngine.GoogleEnhanced && DateTime.UtcNow < _googleCooldownUntilUtc)
            {
                result = null;
            }
            else
            {
                result = effectiveEngine switch
                {
                    TranslationEngine.LaraAi => await TranslateWithLaraAsync(preparedText, sourceCode, targetCode, settings.Tone, ct),
                    TranslationEngine.PollinationsLlm => await TranslateWithPollinationsAsync(preparedText, sourceCode, targetCode, settings.Tone, ct),
                    TranslationEngine.GoogleEnhanced => await TranslateWithGoogleAsync(preparedText, sourceCode, targetCode, ct),
                    TranslationEngine.CustomOpenAiCompatible => await TranslateWithCustomOpenAiAsync(preparedText, sourceCode, targetCode, settings, ct),
                    TranslationEngine.GeminiApi => await TranslateWithGeminiAsync(preparedText, sourceCode, targetCode, settings, ct),
                    _ => await TranslateWithLaraAsync(preparedText, sourceCode, targetCode, settings.Tone, ct)
                };
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            primaryError = ex;
            if (settings.Engine == TranslationEngine.LaraAi && ex.Message.Contains("429"))
                _laraCooldownUntilUtc = DateTime.UtcNow.AddMinutes(3);
            else if (settings.Engine == TranslationEngine.GoogleEnhanced && ex.Message.Contains("429"))
                _googleCooldownUntilUtc = DateTime.UtcNow.AddMinutes(3);
        }

        // Automatic fallback chain so the user is never left hanging (Lara -> Google+ -> MyMemory)
        if (result == null)
        {
            if (settings.Engine != TranslationEngine.LaraAi && DateTime.UtcNow >= _laraCooldownUntilUtc)
            {
                try
                {
                    result = await TranslateWithLaraAsync(preparedText, sourceCode, targetCode, settings.Tone, ct);
                    result = result with { EngineUsed = "Lara AI (fallback)", UsedFallback = true };
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception exLara)
                {
                    primaryError ??= exLara;
                    if (exLara.Message.Contains("429"))
                        _laraCooldownUntilUtc = DateTime.UtcNow.AddMinutes(3);
                }
            }

            if (result == null && settings.Engine != TranslationEngine.GoogleEnhanced && DateTime.UtcNow >= _googleCooldownUntilUtc)
            {
                try
                {
                    result = await TranslateWithGoogleAsync(preparedText, sourceCode, targetCode, ct);
                    result = result with { EngineUsed = "Google+ (fallback)", UsedFallback = true };
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception exGoogle)
                {
                    primaryError = exGoogle;
                    if (exGoogle.Message.Contains("429"))
                        _googleCooldownUntilUtc = DateTime.UtcNow.AddMinutes(3);
                }
            }

            if (result == null && DateTime.UtcNow >= _myMemoryCooldownUntilUtc)
            {
                try
                {
                    result = await TranslateWithMyMemoryAsync(preparedText, sourceCode, targetCode, ct);
                    result = result with { EngineUsed = "MyMemory (fallback)", UsedFallback = true };
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception exMm)
                {
                    if (exMm.Message.Contains("429"))
                        _myMemoryCooldownUntilUtc = DateTime.UtcNow.AddMinutes(5);
                    throw new TranslationFailedException(primaryError ?? exMm);
                }
            }
        }

        if (result == null)
            throw new TranslationFailedException(primaryError ?? new InvalidOperationException("no engine"));

        sw.Stop();
        var cleanMasked = CleanLlmOutput(result.TranslatedText);
        var finalToCache = result with { TranslatedText = cleanMasked, ElapsedMs = sw.ElapsedMilliseconds };

        if (_cache.Count > 150)
            _cache.Clear();
        _cache[cacheKey] = finalToCache;

        var restored = TextPreprocessor.RestoreDiscordTokens(cleanMasked, protectedData.Tokens);
        return finalToCache with { TranslatedText = restored };
    }

    private async Task<TranslationResult> TranslateWithLaraAsync(
        string text, string sourceCode, string targetCode, TranslationTone tone, CancellationToken ct)
    {
        // Leave time for the Google fallback when Lara hangs
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(5));
        ct = limit.Token;

        var (style, instruction) = tone switch
        {
            TranslationTone.GamerCasual => ("fluid", "Casual gamer Discord chat. Use natural slang and relaxed tone like friends playing MMORPGs. Keep __T0__ placeholders untouched."),
            TranslationTone.Faithful => ("faithful", "Natural, accurate translation. Keep __T0__ placeholders untouched."),
            TranslationTone.Creative => ("creative", "Very natural, idiomatic, native-sounding casual Discord message. Keep __T0__ placeholders untouched."),
            TranslationTone.Formal => ("faithful", "Polite, clear, natural tone. Keep __T0__ placeholders untouched."),
            _ => ("fluid", "Natural casual Discord chat message. Sound like a real native speaker texting a friend, not robotic. Keep __T0__ placeholders untouched.")
        };

        var payload = new Dictionary<string, object>
        {
            ["q"] = text,
            ["source"] = sourceCode.Equals("auto", StringComparison.OrdinalIgnoreCase) ? "" : sourceCode,
            ["target"] = targetCode,
            ["style"] = style,
            ["instructions"] = new[] { instruction }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://webapi.laratranslate.com/translate");
        req.Headers.TryAddWithoutValidation("Origin", "https://laratranslate.com");
        req.Headers.TryAddWithoutValidation("Referer", "https://laratranslate.com/");
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new HttpRequestException($"Lara HTTP {(int)res.StatusCode}");

        using var doc = JsonDocument.Parse(body);
        var content = doc.RootElement.GetProperty("content");
        var translated = content.GetProperty("translation").GetString()
            ?? throw new InvalidOperationException("Resposta vazia do Lara");
        string? detected = content.TryGetProperty("source_language", out var sl) ? sl.GetString() : null;

        return new TranslationResult(translated, "Lara AI", 0, detected);
    }

    private async Task<TranslationResult> TranslateWithPollinationsAsync(
        string text, string sourceCode, string targetCode, TranslationTone tone, CancellationToken ct)
    {
        var systemPrompt = BuildLlmSystemPrompt(sourceCode, targetCode, tone);
        var payload = new
        {
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = text }
            },
            model = "openai",
            @private = true
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://text.pollinations.ai/");
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode || string.IsNullOrWhiteSpace(body))
            throw new HttpRequestException($"Pollinations HTTP {(int)res.StatusCode}");

        return new TranslationResult(body.Trim(), "Pollinations IA", 0);
    }

    private async Task<TranslationResult> TranslateWithGoogleAsync(
        string text, string sourceCode, string targetCode, CancellationToken ct)
    {
        var src = LanguageCatalog.Find(sourceCode, allowAuto: true).GoogleCode;
        var tgt = LanguageCatalog.Find(targetCode, allowAuto: false).GoogleCode;

        var url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl={Uri.EscapeDataString(src)}&tl={Uri.EscapeDataString(tgt)}&dt=t&q={Uri.EscapeDataString(text)}";
        using var res = await _http.GetAsync(url, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new HttpRequestException($"Google HTTP {(int)res.StatusCode}");

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var sb = new StringBuilder();
        foreach (var seg in root[0].EnumerateArray())
        {
            if (seg.GetArrayLength() > 0 && seg[0].ValueKind == JsonValueKind.String)
                sb.Append(seg[0].GetString());
        }
        string? detected = root.GetArrayLength() > 2 && root[2].ValueKind == JsonValueKind.String
            ? root[2].GetString()
            : null;

        return new TranslationResult(sb.ToString(), "Google+", 0, detected);
    }

    // 3rd free keyless fallback (low daily cap per IP, used only when Lara and Google fail/rate-limit)
    private async Task<TranslationResult> TranslateWithMyMemoryAsync(
        string text, string sourceCode, string targetCode, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(4));
        ct = limit.Token;

        var src = sourceCode.Equals("auto", StringComparison.OrdinalIgnoreCase)
            ? "autodetect"
            : LanguageCatalog.Find(sourceCode, allowAuto: true).GoogleCode;
        var tgt = LanguageCatalog.Find(targetCode, allowAuto: false).GoogleCode;

        var url = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(text)}&langpair={Uri.EscapeDataString(src + "|" + tgt)}";
        using var res = await _http.GetAsync(url, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new HttpRequestException($"MyMemory HTTP {(int)res.StatusCode}");

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.TryGetProperty("responseStatus", out var statusEl) && statusEl.ValueKind == JsonValueKind.Number)
        {
            var code = statusEl.GetInt32();
            if (code == 429) throw new HttpRequestException("MyMemory HTTP 429");
            if (code != 200) throw new InvalidOperationException($"MyMemory status {code}");
        }

        var translated = root.GetProperty("responseData").GetProperty("translatedText").GetString();
        if (string.IsNullOrWhiteSpace(translated) || translated.StartsWith("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase))
            throw new HttpRequestException("MyMemory HTTP 429");

        string? detected = null;
        if (root.GetProperty("responseData").TryGetProperty("detectedLanguage", out var dl) && dl.ValueKind == JsonValueKind.String)
            detected = dl.GetString();

        return new TranslationResult(translated.Trim(), "MyMemory", 0, detected);
    }

    private async Task<TranslationResult> TranslateWithCustomOpenAiAsync(
        string text, string sourceCode, string targetCode, AppSettings settings, CancellationToken ct)
    {
        var baseUrl = (settings.CustomApiBaseUrl ?? "").Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(baseUrl))
            throw new InvalidOperationException("URL da API customizada não configurada.");

        var endpoint = baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
            ? baseUrl
            : $"{baseUrl}/chat/completions";

        var systemPrompt = BuildLlmSystemPrompt(sourceCode, targetCode, settings.Tone);
        var payload = new
        {
            model = string.IsNullOrWhiteSpace(settings.CustomApiModel) ? "llama-3.3-70b-versatile" : settings.CustomApiModel.Trim(),
            temperature = 0.3,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = text }
            }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
        if (!string.IsNullOrWhiteSpace(settings.CustomApiKey))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CustomApiKey.Trim());
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new HttpRequestException($"API Custom HTTP {(int)res.StatusCode}");

        using var doc = JsonDocument.Parse(body);
        var translated = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? throw new InvalidOperationException("Resposta vazia da API.");

        return new TranslationResult(translated.Trim(), "IA Custom", 0);
    }

    private async Task<TranslationResult> TranslateWithGeminiAsync(
        string text, string sourceCode, string targetCode, AppSettings settings, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(settings.GeminiApiKey))
            throw new InvalidOperationException("Chave Gemini não configurada.");

        var model = string.IsNullOrWhiteSpace(settings.GeminiModel) ? "gemini-2.5-flash-lite" : settings.GeminiModel.Trim();
        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent?key={Uri.EscapeDataString(settings.GeminiApiKey.Trim())}";

        var systemPrompt = BuildLlmSystemPrompt(sourceCode, targetCode, settings.Tone);
        var payload = new
        {
            systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
            contents = new[] { new { role = "user", parts = new[] { new { text } } } },
            generationConfig = new { temperature = 0.3 }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new HttpRequestException($"Gemini HTTP {(int)res.StatusCode}");

        using var doc = JsonDocument.Parse(body);
        var parts = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts");
        var translated = string.Concat(parts.EnumerateArray().Select(p => p.GetProperty("text").GetString()));

        return new TranslationResult(translated.Trim(), "Gemini API", 0);
    }

    private static string BuildLlmSystemPrompt(string sourceCode, string targetCode, TranslationTone tone)
    {
        var srcName = sourceCode.Equals("auto", StringComparison.OrdinalIgnoreCase)
            ? "the detected language"
            : LanguageCatalog.Find(sourceCode, allowAuto: true).EnglishName;
        var tgtName = LanguageCatalog.Find(targetCode, allowAuto: false).EnglishName;

        var toneDesc = tone switch
        {
            TranslationTone.GamerCasual => "casual gamer Discord chat (use natural gaming expressions and friendly slang)",
            TranslationTone.Faithful => "accurate and clear while staying natural",
            TranslationTone.Creative => "very idiomatic, expressive, native-sounding chat message",
            TranslationTone.Formal => "polite, well-structured, and respectful",
            _ => "natural casual Discord chat message, like a native speaker texting a friend"
        };

        return $"You are an expert Discord chat translator. Translate the user's message from {srcName} to {tgtName} in a {toneDesc} style. " +
               "Keep every placeholder like __T0__, __T1__ exactly unchanged, preserve Discord markdown (**bold**, *italic*, ~~strike~~, ||spoiler||), " +
               "and adapt laughs/slang naturally. Output ONLY the translated message with no quotes, no explanation, and no notes.";
    }

    private static string CleanLlmOutput(string raw)
    {
        var s = raw.Trim();
        // Strip accidental wrapping quotes added by LLMs when original wasn't quoted
        if (s.Length >= 2 && s.StartsWith('"') && s.EndsWith('"') && s.IndexOf('"', 1) == s.Length - 1)
            s = s[1..^1].Trim();
        return s;
    }
}
