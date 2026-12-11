using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace FocusLock.Core;

public sealed record AppRule(string Path, string Name, string? Signer = null, string? Publisher = null, string Match = "Auto", bool WholeBrowser = false);
public sealed record Policy(List<AppRule> BlockApps, List<AppRule> AllowApps, List<string> Domains, List<string> Lessons, List<string> Addresses, bool Force)
{
    public static Policy Empty() => new([], [], [], [], [], false);

    public Policy Validate()
    {
        if(BlockApps==null || AllowApps==null || Domains==null || Lessons==null || Addresses==null || Domains.Any(string.IsNullOrWhiteSpace)) throw new ArgumentException("Invalid policy lists.");
        foreach (var app in BlockApps.Concat(AllowApps))
        {
            if (app==null || app.Match is not ("Auto" or "Path" or "Name" or "Signer" or "Publisher") ||
                (app.Match=="Signer" && string.IsNullOrEmpty(app.Signer)) || (app.Match=="Publisher" && string.IsNullOrEmpty(app.Publisher)) || string.IsNullOrWhiteSpace(app.Path) || !System.IO.Path.IsPathFullyQualified(app.Path) || app.Path.StartsWith(@"\\") ||
                !app.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(System.IO.Path.GetFileName(app.Path), app.Name, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a local executable.");
        }
        var domains = Domains.Select(Domain).Distinct().ToList();
        foreach (var lesson in Lessons)
            if (!Uri.TryCreate(lesson, UriKind.Absolute, out var uri) || uri.Scheme != "https" ||
                uri.UserInfo != "" || uri.Fragment != "" || lesson.Any(char.IsWhiteSpace) || lesson.Contains('|') || lesson.Contains('*') || lesson.Contains('^'))
                throw new ArgumentException("Use an exact HTTPS lesson URL.");
        foreach (var address in Addresses)
            if (!IPAddress.TryParse(address, out var ip) || IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal ||
                ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any))
                throw new ArgumentException("Invalid remote IP address.");
        return this with { Domains = domains };
    }

    public static string Domain(string value)
    {
        var name = new IdnMapping().GetAscii(value.Trim().TrimEnd('.')).ToLowerInvariant();
        if (Uri.CheckHostName(name) != UriHostNameType.Dns || !name.Contains('.') || name.Contains('*'))
            throw new ArgumentException("Enter a domain such as youtube.com.");
        return name;
    }
}

public sealed record Session(DateTimeOffset End, DateTimeOffset Saved, double Seconds, bool Strict, Policy Policy, double Length = 0)
{
    public static Session Start(int minutes, bool strict, Policy policy, DateTimeOffset now)
    {
        if (minutes is < 1 or > 1440) throw new ArgumentException("Choose 1–1440 minutes.");
        return new(now.AddMinutes(minutes), now, minutes * 60, strict, policy.Validate(), minutes * 60);
    }

    public double Restore(DateTimeOffset now) => now < Saved ? 0 : Math.Clamp((End - now).TotalSeconds, 0, Seconds);
}

public sealed class Countdown(double seconds, TimeProvider time)
{
    private readonly long start = time.GetTimestamp();
    public double Remaining => Math.Max(0, seconds - time.GetElapsedTime(start).TotalSeconds);
}

public sealed record Template(string Name, int Minutes, bool Strict, Policy Policy);
public sealed record Plan(DateTimeOffset When, Template Template);
public sealed class State
{
    public string? Password { get; set; }
    public string? Recovery { get; set; }
    public int Failures { get; set; }
    public DateTimeOffset Retry { get; set; }
    public Policy Policy { get; set; } = Policy.Empty();
    public Session? Session { get; set; }
    public List<Template> Templates { get; set; } = [];
    public Plan? Schedule { get; set; }
    public int Completed { get; set; }
    public int Interrupted { get; set; }
}
public sealed record Request(string Action, string? Secret = null, Policy? Policy = null, int Minutes = 25, bool Strict = false,
    string? Name = null, DateTimeOffset? When = null, string? Replacement = null);
public sealed record View(bool Enrolled, Policy Policy, int Seconds, bool Strict, List<Template> Templates, Plan? Schedule,
    int Completed, int Interrupted, string Network, Dictionary<string,DateTimeOffset> Browsers, int Length = 0);
public sealed record Reply(bool Ok, string Message, View? View = null, string? Key = null);
public static class Wire
{
    public const string Pipe = "FocusLockUltimate.v1";
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static async System.Threading.Tasks.Task<T> Read<T>(Stream stream, System.Threading.CancellationToken ct)
    {
        byte[] size = new byte[4];
        await stream.ReadExactlyAsync(size, ct);
        int length = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(size);
        if (length is < 1 or > 4194304) throw new InvalidDataException("Invalid message size.");
        byte[] bytes = new byte[length];
        await stream.ReadExactlyAsync(bytes, ct);
        return JsonSerializer.Deserialize<T>(bytes, Json) ?? throw new InvalidDataException();
    }
    public static async System.Threading.Tasks.Task Write<T>(Stream stream,T value,System.Threading.CancellationToken ct)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Json);
        if (bytes.Length > 4194304) throw new InvalidDataException("Policy exceeds transport capacity.");
        var prefix = new byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(prefix, bytes.Length);
        await stream.WriteAsync(prefix, ct);
        await stream.WriteAsync(bytes, ct);
        await stream.FlushAsync(ct);
    }
}



