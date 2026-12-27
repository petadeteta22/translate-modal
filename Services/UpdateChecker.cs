using System;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace PetaTranslator.Services;

public sealed record UpdateInfo(Version LatestVersion, string ReleaseUrl);

/// <summary>
/// Optional lightweight update check against GitHub Releases.
/// Disabled by default until ReleasesApiUrl is configured, so zero background requests
/// run before the repository is published. Never auto-downloads or executes code.
/// </summary>
public static class UpdateChecker
{
    public const string ReleasesApiUrl = "https://api.github.com/repos/petadeteta22/translate-modal/releases/latest";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(4)
    };

    static UpdateChecker()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("TranslateModal/1.2.1");
        Http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public static async Task<UpdateInfo?> CheckAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(ReleasesApiUrl))
            return null;

        try
        {
            using var res = await Http.GetAsync(ReleasesApiUrl, ct);
            if (!res.IsSuccessStatusCode) return null;

            var json = await res.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() : null;
            var htmlUrl = root.TryGetProperty("html_url", out var u) ? u.GetString() : null;
            if (string.IsNullOrWhiteSpace(tag) || string.IsNullOrWhiteSpace(htmlUrl))
                return null;

            if (!Uri.TryCreate(htmlUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                return null;

            var cleaned = tag.Trim().TrimStart('v', 'V').Split('-')[0];
            if (!Version.TryParse(cleaned, out var latest))
                return null;

            var current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
            if (latest > current)
                return new UpdateInfo(latest, uri.ToString());
        }
        catch { }
        return null;
    }

    public static void OpenUrlSafely(string url)
    {
        try
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
                Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
        }
        catch { }
    }
}
