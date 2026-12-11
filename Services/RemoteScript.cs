using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace HelpDesk_Pro_Tools.Services;

/// <summary>scripts.json entries whose path is an https:// URL instead of a file.</summary>
public static class RemoteScript
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    /// <summary>True for an https:// URL (http:// is not accepted for scripts that get run).</summary>
    public static bool IsUrl(string path) =>
        Uri.TryCreate(path, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    /// <summary>True when the URL points at a .ps1 that should be downloaded and run (anything else is opened in the browser).</summary>
    public static bool IsPowerShellScript(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.AbsolutePath.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Downloads the script to a new folder under %TEMP%\HelpDeskProTools\Scripts and returns the file path.
    /// Every click downloads it again, so the button always runs what the URL serves now.
    /// </summary>
    public static async Task<string> DownloadAsync(string url)
    {
        var uri = new Uri(url);
        var fileName = Path.GetFileName(Uri.UnescapeDataString(uri.AbsolutePath));
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            fileName = "script.ps1";

        var folder = Path.Combine(Path.GetTempPath(), "HelpDeskProTools", "Scripts", Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, fileName);

        using var response = await Http.GetAsync(uri);
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync();
        await File.WriteAllBytesAsync(target, bytes);
        return target;
    }
}
