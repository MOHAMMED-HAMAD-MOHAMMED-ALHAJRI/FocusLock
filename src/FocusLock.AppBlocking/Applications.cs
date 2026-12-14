using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using Microsoft.Win32;
using FocusLock.Core;

namespace FocusLock.AppBlocking;

public static class Applications
{
    private static readonly HashSet<string> Protected = new(StringComparer.OrdinalIgnoreCase)
    {
        "winword.exe","acrord32.exe","acrobat.exe","sumatrapdf.exe","foxitpdfreader.exe","narrator.exe","magnify.exe",
        "osk.exe","taskmgr.exe","explorer.exe","msmpeng.exe","securityhealthsystray.exe","nvda.exe","jfw.exe",
        "focuslock.desktop.exe","focuslock.service.exe","chrome.exe","msedge.exe","firefox.exe"
    };
    private static readonly string[] SystemRoots = new[]
    {
        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"Microsoft","Windows Defender")
    }.Concat(new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86}
        .SelectMany(folder=>new[]{"Windows Defender","Windows Defender Advanced Threat Protection","Windows Security","Windows NT","WindowsPowerShell"}
        .Select(name=>Path.Combine(Environment.GetFolderPath(folder),name))))
        .Select(root=>Path.TrimEndingDirectorySeparator(root)+Path.DirectorySeparatorChar).ToArray();

    private static readonly string[] SystemPackages =
    [
        "MicrosoftWindows.Client.", "Microsoft.Windows.", "Microsoft.SecHealthUI_",
        "Microsoft.WindowsStore_", "Microsoft.DesktopAppInstaller_", "Microsoft.WindowsNotepad_",
        "Microsoft.WindowsAlarms_", "Microsoft.GetHelp_", "Microsoft.BingWeather_", "Microsoft.BingNews_", "Microsoft.WindowsCalculator_", "Microsoft.ScreenSketch_", "Microsoft.WindowsTerminal_",
        "Microsoft.Windows.Photos_", "Microsoft.WindowsCamera_", "Microsoft.Paint_"
    ];

    public static bool IsBrowser(string path)=>Path.GetFileName(path).ToLowerInvariant() is "chrome.exe" or "msedge.exe" or "firefox.exe";
    public static bool SafeTarget(string path,bool includeBrowsers=false)
    {
        if(!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\"))return false;
        path=Path.GetFullPath(path);
        if((Protected.Contains(Path.GetFileName(path)) && !(includeBrowsers && IsBrowser(path))) || SystemRoots.Any(root=>path.StartsWith(root,StringComparison.OrdinalIgnoreCase)))return false;
        const string apps=@"\WindowsApps\";
        int index=path.IndexOf(apps,StringComparison.OrdinalIgnoreCase);
        return index<0 || !SystemPackages.Any(name=>path.AsSpan(index+apps.Length).StartsWith(name,StringComparison.OrdinalIgnoreCase));
    }
    // Verifying a signature hashes the whole file (hundreds of MB for Electron apps and games), so the result
    // is cached per file version instead of being recomputed for every process on every sweep.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string,long,DateTime),AppRule> Described=new();
    public static AppRule Describe(string path)
    {
        path = Path.GetFullPath(path);
        var file = new FileInfo(path);
        var version = (path.ToLowerInvariant(), file.Exists ? file.Length : -1, file.Exists ? file.LastWriteTimeUtc : default);
        if (Described.TryGetValue(version, out var known)) return known;
        if (Described.Count > 512) Described.Clear();
        return Described[version] = DescribeUncached(path);
    }
    private static AppRule DescribeUncached(string path)
    {
        string? signer = null, publisher = null;
        try
        {
            using var cert = Trust.Signer(path);
            if (cert != null) { signer = cert.GetCertHashString(); publisher = cert.Subject; }
        }
        catch (System.Security.Cryptography.CryptographicException) { }
        return new(path, Path.GetFileName(path), signer, publisher);
    }
    public static bool Matches(AppRule rule, AppRule actual)
    {
        bool path=string.Equals(rule.Path,actual.Path,StringComparison.OrdinalIgnoreCase);
        bool name=string.Equals(rule.Name,actual.Name,StringComparison.OrdinalIgnoreCase);
        bool signer=name && rule.Signer!=null && rule.Signer==actual.Signer;
        bool publisher=name && rule.Publisher!=null && rule.Publisher==actual.Publisher;
        return rule.Match switch
        {
            "Path"=>path, "Name"=>name, "Signer"=>signer, "Publisher"=>publisher,
            "Auto"=>path || signer || publisher, _=>false
        };
    }
    public sealed record Entry(string Path,string Name,string IconPath,int IconIndex=0);
    public static IEnumerable<string> Catalog()=>Discover().Where(entry=>entry.Path.Length>0).Select(entry=>entry.Path);
    public static List<Entry> Discover()
    {
        var launchers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var logos=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        StartMenu.Collect(launchers,logos);
        var result=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
        foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
        foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32})
        {
            using var root=RegistryKey.OpenBaseKey(hive,view);
            using var list=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
            if(list==null)continue;
            foreach(var key in list.GetSubKeyNames())
            {
                using var item=list.OpenSubKey(key);
                if(item?.GetValue("DisplayName") is not string name || string.IsNullOrWhiteSpace(name) ||
                    item.GetValue("SystemComponent") is 1 || item.GetValue("ParentKeyName")!=null)continue;
                var raw=Environment.ExpandEnvironmentVariables(item.GetValue("DisplayIcon") as string??"").Trim();
                int iconIndex=0;
                int comma=raw.LastIndexOf(',');
                if(comma>=0 && int.TryParse(raw[(comma+1)..],out iconIndex))raw=raw[..comma];
                var icon=raw.Trim().Trim('"');
                string? target=launchers.FirstOrDefault(link=>link.Value.Equals(name,StringComparison.OrdinalIgnoreCase)).Key;
                if(target==null && item.GetValue("InstallLocation") is string location && Path.IsPathFullyQualified(location.Trim('"')))
                {
                    var prefix=Path.TrimEndingDirectorySeparator(location.Trim('"'))+Path.DirectorySeparatorChar;
                    var candidates=launchers.Keys.Where(p=>p.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                    if(candidates.Length==1)target=candidates[0];
                }
                if(target==null && Path.IsPathFullyQualified(icon) && File.Exists(icon) && icon.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
                {
                    var stem=Path.GetFileNameWithoutExtension(icon);
                    if(!SafeTarget(icon,true))continue;
                    if(!stem.Contains("unins",StringComparison.OrdinalIgnoreCase) && !stem.Contains("setup",StringComparison.OrdinalIgnoreCase) &&
                       !stem.Equals("update",StringComparison.OrdinalIgnoreCase) && !stem.Equals("installer",StringComparison.OrdinalIgnoreCase))
                        target=Path.GetFullPath(icon);
                }
                if(target!=null && !SafeTarget(target,true))continue;
                result.TryAdd(target??("name:"+name),new(target??"",name,icon,iconIndex));
            }
        }
        foreach(var (path,title) in launchers)
        {
            if(!path.Contains(@"\WindowsApps\",StringComparison.OrdinalIgnoreCase))continue;
            var name=title;
            if(path.Contains(@"\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase) && !name.Contains("Codex",StringComparison.OrdinalIgnoreCase))
                name+=" (Codex)";
            result.TryAdd(path,new(path,name,logos.GetValueOrDefault(path,path)));
        }
        return result.Values.OrderBy(entry=>entry.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    [DllImport("advapi32",SetLastError=true)]
    private static extern bool OpenProcessToken(IntPtr process,uint access,out Microsoft.Win32.SafeHandles.SafeAccessTokenHandle token);
    [DllImport("kernel32",SetLastError=true)] private static extern bool IsProcessCritical(IntPtr process,out bool critical);
    public sealed record CloseAttempt(long FirstSeen,IntPtr RequestedWindow);
    /// <param name="escalate">Kill what a close request did not end: at once for a process started after
    /// <paramref name="freshSince"/>, otherwise after a grace period (5 s with Force, 15 s without).</param>
    public static void Sweep(Policy policy, string sid, Dictionary<(int,long),CloseAttempt> closing, bool escalate = false, DateTime? freshSince = null)
    {
        var seen = new HashSet<(int,long)>();
        var names = policy.BlockApps.Select(x=>Path.GetFileNameWithoutExtension(x.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (names.Count == 0) return;
        foreach (var p in Process.GetProcesses())
        using (p)
        try
        {
            if (!names.Contains(p.ProcessName) || p.SessionId == 0 || !OpenProcessToken(p.Handle,8,out var token)) continue;
            using (token) using (var identity = new WindowsIdentity(token.DangerousGetHandle()))
                if (identity.User?.Value != sid) continue;
            var path = p.MainModule?.FileName;
            if (path == null || !SafeTarget(path,true)) continue;
            var actual = Describe(path);
            if (policy.AllowApps.Any(r=>Matches(r,actual)) || !policy.BlockApps.Any(r=>Matches(r,actual) && (!IsBrowser(path) || r.WholeBrowser))) continue;
            var started = p.StartTime.ToUniversalTime();
            var key = (p.Id,started.Ticks);
            seen.Add(key);
            if (!IsProcessCritical(p.Handle,out bool critical) || critical) continue;
            var now=Environment.TickCount64;
            if(!closing.TryGetValue(key,out var attempt))closing[key]=attempt=new(now,IntPtr.Zero);
            bool fresh = freshSince is {} since && started > since;
            if(escalate && (fresh || now-attempt.FirstSeen>=(policy.Force?5000:15000))){p.Kill(true);continue;}
            var window=p.MainWindowHandle;
            if(window!=IntPtr.Zero && window!=attempt.RequestedWindow && p.CloseMainWindow())
                closing[key]=attempt with{RequestedWindow=window};
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException or UnauthorizedAccessException or AggregateException) { }
        foreach (var key in closing.Keys.Except(seen).ToArray()) closing.Remove(key);
    }
}











