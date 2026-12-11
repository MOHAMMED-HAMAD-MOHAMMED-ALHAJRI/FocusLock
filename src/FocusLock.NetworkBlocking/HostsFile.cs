using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace FocusLock.NetworkBlocking;

/// <summary>
/// System-wide domain blocking through the Windows hosts file, so blocked sites fail in every browser
/// (Firefox, Brave, private windows, browsers without the extension), not only where the extension runs.
/// The service owns one marked block in the file and rewrites only that block.
/// </summary>
public static class HostsFile
{
    public const string Begin = "# BEGIN FocusLock (managed during focus sessions; edits here are overwritten)";
    public const string End = "# END FocusLock";
    private static readonly string[] Prefixes = ["www.", "m.", "mobile."];

    public static string DefaultPath => Path.Combine(Environment.SystemDirectory, "drivers", "etc", "hosts");

    /// <summary>
    /// Host names to sinkhole. A domain that contains an allowed lesson URL is left out: the hosts file cannot
    /// allow one URL on a blocked domain, so that domain stays blocked by the browser extension only.
    /// </summary>
    public static List<string> Names(IEnumerable<string> domains, IEnumerable<string> lessons)
    {
        var lessonHosts = lessons
            .Select(lesson => Uri.TryCreate(lesson, UriKind.Absolute, out var uri) ? uri.IdnHost.ToLowerInvariant() : null)
            .OfType<string>().ToArray();
        var names = new List<string>();
        foreach (var raw in domains)
        {
            var domain = raw.Trim().TrimEnd('.').ToLowerInvariant();
            // "www.site.com" is treated as the whole site; its variants are built from "site.com".
            if (domain.StartsWith("www.", StringComparison.Ordinal) && domain.IndexOf('.', 4) > 0) domain = domain[4..];
            if (domain.Length == 0 || lessonHosts.Any(host => Covers(domain, host))) continue;
            names.Add(domain);
            foreach (var prefix in Prefixes) names.Add(prefix + domain);
        }
        return names.Distinct().ToList();
    }

    private static bool Covers(string domain, string host) =>
        host == domain || host.EndsWith("." + domain, StringComparison.Ordinal) ||
        domain.EndsWith("." + host, StringComparison.Ordinal);

    /// <summary>Returns the file text with the FocusLock block replaced (or removed when names is empty).</summary>
    public static string Render(string existing, IReadOnlyCollection<string> names)
    {
        var kept = new List<string>();
        bool inside = false;
        foreach (var line in existing.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.Trim() == Begin) { inside = true; continue; }
            if (inside) { if (line.Trim() == End) inside = false; continue; }
            kept.Add(line);
        }
        while (kept.Count > 0 && kept[^1].Trim().Length == 0) kept.RemoveAt(kept.Count - 1);
        var text = new StringBuilder(string.Join("\r\n", kept));
        if (names.Count > 0)
        {
            if (text.Length > 0) text.Append("\r\n\r\n");
            text.Append(Begin).Append("\r\n");
            foreach (var name in names) text.Append("0.0.0.0 ").Append(name).Append("\r\n").Append(":: ").Append(name).Append("\r\n");
            text.Append(End);
        }
        return text.Append("\r\n").ToString();
    }

    [DllImport("dnsapi", EntryPoint = "DnsFlushResolverCache")]
    private static extern bool FlushResolverCache();

    /// <summary>Writes the block when it differs from the file. Returns true when the file changed.</summary>
    public static bool Apply(IReadOnlyCollection<string> names, string? path = null)
    {
        path ??= DefaultPath;
        string existing = File.Exists(path) ? File.ReadAllText(path) : "";
        if (names.Count == 0 && !existing.Contains(Begin, StringComparison.Ordinal)) return false;
        string next = Render(existing, names);
        if (next == existing) return false;
        for (int attempt = 1; ; attempt++)
        {
            try { File.WriteAllText(path, next, new UTF8Encoding(false)); break; }
            catch (IOException) when (attempt < 5) { Thread.Sleep(200 * attempt); }
        }
        if (path == DefaultPath)
            try { FlushResolverCache(); } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
        return true;
    }
}
