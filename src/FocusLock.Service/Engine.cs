using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using FocusLock.Core;
using FocusLock.AppBlocking;
using FocusLock.NetworkBlocking;
using FocusLock.Storage;
using FocusLock.Security;

namespace FocusLock.Service;
internal sealed class Engine : IDisposable
{
    private readonly Vault vault;
    private readonly Journal journal;
    private readonly string owner;
    private readonly NetworkPolicy network=new();
    private readonly Dictionary<(int,long),Applications.CloseAttempt> closing=[];
    private readonly Dictionary<string,DateTimeOffset> browsers=[];
    private readonly Dictionary<(int,long),Applications.CloseAttempt> stray=[];
    private static readonly (string Name,string Exe)[] Instrumented=[("chrome","chrome.exe"),("edge","msedge.exe")];
    private static readonly TimeSpan ExtensionGrace=TimeSpan.FromSeconds(90);
    private DateTimeOffset enforceSince=Now;
    private string hostsStatus="";
    private State state;
    private Countdown? clock;
    private long checkpoint,verify;
    private volatile bool networkChanged=true;
    private string networkStatus="Idle";
    private readonly string firewall;
    private static DateTimeOffset Now=>DateTimeOffset.UtcNow;
    public Engine(string directory,string sid)
    {
        owner=sid;
        vault=new(directory);
        state=vault.Load(); journal=new(directory); journal.Record("Engine started");
        try { firewall=NetworkPolicy.Firewall(); } catch { firewall="Firewall status unavailable"; }
        if(state.Session is {} saved) clock=new(saved.Restore(Now),TimeProvider.System);
        Hosts(state.Session?.Policy);
        NetworkChange.NetworkAddressChanged+=Changed;
    }
    private void Changed(object? sender,EventArgs args)=>networkChanged=true;
    // System-wide block: keeps blocked domains unreachable in every browser, extension or not.
    private void Hosts(Policy? policy)
    {
        try
        {
            List<string> names=policy==null?new():HostsFile.Names(policy.Domains,policy.Lessons);
            if(HostsFile.Apply(names)) journal.Record(names.Count>0?$"Hosts block applied ({names.Count})":"Hosts block removed");
            hostsStatus=names.Count>0?$" • hosts {names.Count}":"";
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {
            hostsStatus=" • hosts failed"; journal.Record("Hosts update failed: "+e.Message);
        }
    }
    // What the process sweep needs, copied under the engine lock so the slow sweep itself runs outside it
    // and never holds up requests from the desktop app or the browsers.
    public sealed record Enforcement(Policy Policy,DateTime StartedUtc,List<AppRule> StrayBrowsers);
    public Enforcement? Snapshot()
    {
        if(state.Session is not {} session) return null;
        // Chrome or Edge running without a live extension heartbeat (extension disabled or removed) gets closed,
        // otherwise disabling the extension would undo the site list. Other browsers rely on the hosts block.
        var stray=session.Policy.Domains.Count==0 || Now-enforceSince<ExtensionGrace ? new List<AppRule>() : Instrumented
            .Where(b=>!browsers.TryGetValue(b.Name,out var seen) || Now-seen>ExtensionGrace)
            .Select(b=>new AppRule(@"C:\"+b.Exe,b.Exe,Match:"Name",WholeBrowser:true)).ToList();
        return new(session.Policy,enforceSince.UtcDateTime,stray);
    }
    // Runs on the ticker thread only; it alone touches the close-attempt tables.
    public void Enforce(Enforcement? work)
    {
        if(work==null) { closing.Clear(); stray.Clear(); return; }
        // A blocked app opened during the session is killed at once; one already open when the session
        // started is asked to close and killed after a grace period (tray apps ignore a close request).
        Applications.Sweep(work.Policy,owner,closing,escalate:true,freshSince:work.StartedUtc);
        if(work.StrayBrowsers.Count==0) stray.Clear();
        else Applications.Sweep(Policy.Empty() with { BlockApps=work.StrayBrowsers,Force=true },owner,stray,escalate:true);
    }
    private void Save()=>vault.Save(state);
    private int Seconds=>(int)Math.Ceiling(clock?.Remaining??0);
    private void Authenticate(string? input,bool recovery=false)
    {
        if(state.Retry>Now && state.Retry-Now<TimeSpan.FromMinutes(6)) throw new ArgumentException("Retry after "+state.Retry.ToLocalTime().ToString("T"));
        if(!Secrets.Verify(input,recovery?state.Recovery:state.Password))
        {
            state.Failures=Math.Min(9,state.Failures+1);
            state.Retry=Now.AddSeconds(Math.Min(300,1<<state.Failures)); Save();
            throw new ArgumentException("Invalid credential.");
        }
        state.Failures=0; state.Retry=default;
    }
    private void Start(Template template,bool savePolicy=false)
    {
        if(state.Session!=null) throw new ArgumentException("A session is already active.");
        var session=Session.Start(template.Minutes,template.Strict,template.Policy,Now);
        network.Apply(session.Policy.Addresses.ToArray(),owner);
        Hosts(session.Policy); enforceSince=Now;
        if(savePolicy) state.Policy=session.Policy;
        journal.Record("Session started"); state.Session=session; clock=new(session.Seconds,TimeProvider.System);
        networkChanged=false; verify=Environment.TickCount64; checkpoint=verify;
        networkStatus=$"WFP • {session.Policy.Addresses.Count}";
        Save();
    }
    private void End(bool completed)
    {
        network.Dispose(); clock=null; Hosts(null); state.Session=null; networkStatus="Idle";
        if(completed) state.Completed++; else state.Interrupted++;
        journal.Record(completed?"Session completed":"Session interrupted");
        Save();
    }
    public void Tick()
    {
        if(state.Session is {} session)
        {
            if(Seconds<=0) { End(true); return; }
            if(networkChanged || Environment.TickCount64-verify>60000)
            {
                networkChanged=false; verify=Environment.TickCount64;
                try { network.Apply(session.Policy.Addresses.ToArray(),owner); networkStatus=$"WFP • {session.Policy.Addresses.Count}"; }
                catch(InvalidOperationException e) { networkStatus=e.Message; journal.Record(networkStatus); }
                Hosts(session.Policy);
            }
            if(Environment.TickCount64-checkpoint>=5000)
            {
                if(Math.Abs(((session.End-Now).TotalSeconds-clock!.Remaining))>20) journal.Record("Wall clock jumped during active session");
                checkpoint=Environment.TickCount64;
                state.Session=session with { Saved=Now,Seconds=clock!.Remaining,End=Now.AddSeconds(clock.Remaining) };
                Save();
            }
        }
        else if(state.Schedule is {} plan && plan.When<=Now)
        {
            state.Schedule=null; Save();
            if(Now-plan.When<TimeSpan.FromMinutes(1)) Start(plan.Template);
        }
    }
    public Reply Handle(Request req)
    {
        string? key=null;
        if(req.Action=="enroll")
        {
            if(state.Password!=null || !Secrets.Valid(req.Secret)) throw new ArgumentException("Use a 6–12 digit PIN or a password of 10–128 characters.");
            key=Secrets.Recovery(); state.Password=Secrets.Hash(req.Secret!); state.Recovery=Secrets.Hash(key); Save();
        }
        else if(req.Action=="recover")
        {
            if(!Secrets.Valid(req.Replacement)) throw new ArgumentException("Enter a valid replacement PIN or password.");
            Authenticate(req.Secret,true); state.Password=Secrets.Hash(req.Replacement!); key=Secrets.Recovery(); state.Recovery=Secrets.Hash(key);
            state.Schedule=null;
            if(state.Session!=null) End(false); else Save();
        }
        else if(req.Action=="browser" && req.Name is "chrome" or "edge") browsers[req.Name]=Now;
        else if(req.Action!="status")
        {
            if(state.Password==null) throw new ArgumentException("Complete security setup first.");
            Authenticate(req.Secret);
            if(req.Action=="stop")
            {
                if(state.Session==null || state.Session.Strict) throw new ArgumentException("Strict sessions require the recovery key to end early.");
                End(false);
            }
            else
            {
                if(state.Session!=null) throw new ArgumentException("Settings are locked during the session.");
                var template=new Template(req.Name??"Focus",req.Minutes,req.Strict,(req.Policy??state.Policy).Validate());
                switch(req.Action)
                {
                    case "save": state.Policy=template.Policy; break;
                    case "start": Start(template); break;
                    case "save-start": Start(template,true); break;
                    case "template":
                        Session.Start(req.Minutes,req.Strict,template.Policy,Now);
                        state.Templates.RemoveAll(t=>t.Name==template.Name); state.Templates.Add(template); break;
                    case "schedule":
                        Session.Start(req.Minutes,req.Strict,template.Policy,Now);
                        if(req.When==null || req.When<=Now) throw new ArgumentException("Choose a future time.");
                        state.Schedule=new(req.When.Value,template); break;
                    case "unschedule": state.Schedule=null; break;
                    case "password":
                        if(!Secrets.Valid(req.Replacement)) throw new ArgumentException("Invalid new password.");
                        state.Password=Secrets.Hash(req.Replacement!); break;
                    default: throw new ArgumentException("Unknown request.");
                }
                Save();
            }
        }
        return new(true,"OK",new(state.Password!=null,state.Session?.Policy??state.Policy,Seconds,state.Session?.Strict??false,
            state.Templates,state.Schedule,state.Completed,state.Interrupted,firewall+" • "+networkStatus+hostsStatus,browsers,(int)(state.Session?.Length??0)),key);
    }
    public void Dispose() { journal.Record("Engine stopped"); NetworkChange.NetworkAddressChanged-=Changed; network.Dispose(); }
}



