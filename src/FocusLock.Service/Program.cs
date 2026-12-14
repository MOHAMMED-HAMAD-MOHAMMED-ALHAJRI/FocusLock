using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using System.Threading.Tasks;
using FocusLock.Core;

namespace FocusLock.Service;
internal static class Program
{
    private static async Task Main(string[] args)
    {
        if(args.Length>0 && args[0].StartsWith("chrome-extension://",StringComparison.Ordinal))
        {
            using var input=Console.OpenStandardInput(); using var output=Console.OpenStandardOutput();
            try
            {
                var request=await Wire.Read<Request>(input,CancellationToken.None);
                if(request.Action!="browser" || request.Name is not ("chrome" or "edge")) return;
                while(true)
                {
                    var reply=await Client.Send(new("status"));
                    var view=reply.View!;
                    await Wire.Write(output,new { seconds=view.Seconds,domains=view.Seconds>0?view.Policy.Domains:[],
                        lessons=view.Seconds>0?view.Policy.Lessons:[] },CancellationToken.None);
                    using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(8));
                    var ack=await Wire.Read<Request>(input,timeout.Token);
                    if(ack.Action=="applied") await Client.Send(request);
                    await Task.Delay(2000);
                }
            }
            catch { return; }
        }
        // Run by the MSI on uninstall: an active session keeps its hosts block when the service stops,
        // so removing the program must take that block out too.
        else if(args is ["--cleanup"]) { try { FocusLock.NetworkBlocking.HostsFile.Apply([]); } catch(Exception e) when(e is IOException or UnauthorizedAccessException) { } }
        else ServiceBase.Run(new FocusService());
    }
}
internal sealed class FocusService : ServiceBase
{
    private CancellationTokenSource? stop;
    private Task? workers;
    private Engine? engine;
    private readonly object gate=new();
    private string owner="";
    public FocusService() { ServiceName="FocusLockService"; CanShutdown=true; }
    protected override void OnStart(string[] args)
    {
        owner=Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\FocusLock Ultimate","Owner",null) as string ?? throw new InvalidDataException("Missing installation owner.");
        var sid=new SecurityIdentifier(owner);
        var directory=Path.Combine(AppContext.BaseDirectory,"Data");
        engine=new(directory,owner);
        stop=new();
        workers=Task.WhenAll(Ticker(stop.Token),Listen(sid,stop.Token));
        _=workers.ContinueWith(t=>Environment.FailFast("FocusLock service stopped.",t.Exception),TaskContinuationOptions.OnlyOnFaulted);
    }
    private async Task Ticker(CancellationToken token)
    {
        try
        {
            using var timer=new PeriodicTimer(TimeSpan.FromSeconds(1));
            while(await timer.WaitForNextTickAsync(token))
            {
                Engine.Enforcement? work;
                lock(gate) { engine!.Tick(); work=engine.Snapshot(); }
                engine.Enforce(work);
            }
        }
        catch(OperationCanceledException) when(token.IsCancellationRequested) { }
        catch(Exception e) { Environment.FailFast("FocusLock state or enforcement failure",e); }
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static string? CurrentSid()
    {
        using var identity=WindowsIdentity.GetCurrent();
        return identity.User?.Value;
    }
    private async Task Listen(SecurityIdentifier sid,CancellationToken token)
    {
        _=CurrentSid();
        var acl=new PipeSecurity();
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
        acl.AddAccessRule(new PipeAccessRule(sid,PipeAccessRights.ReadWrite,AccessControlType.Allow));
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null),PipeAccessRights.FullControl,AccessControlType.Allow));
        // Several clients poll at once (window, close agent, one bridge per browser): each connection is served
        // on its own task while a fresh pipe instance is already waiting for the next caller.
        while(!token.IsCancellationRequested)
        {
            var pipe=NamedPipeServerStreamAcl.Create(Wire.Pipe,PipeDirection.InOut,NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,acl);
            try { await pipe.WaitForConnectionAsync(token); }
            catch(OperationCanceledException) { pipe.Dispose(); break; }
            catch(IOException) { pipe.Dispose(); continue; }
            _=Serve(pipe,token);
        }
    }
    private async Task Serve(NamedPipeServerStream pipe,CancellationToken token)
    {
        using(pipe)
        {
            try
            {
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(8000);
                var req=await Wire.Read<Request>(pipe,timeout.Token);
                string? identity=null;
                pipe.RunAsClient(()=>{ identity=CurrentSid(); });
                if(identity!=owner) { await Wire.Write(pipe,new Reply(false,"This Windows account does not own the installation."),timeout.Token); }
                else {
                Reply reply;
                try { lock(gate) reply=engine!.Handle(req); }
                catch(Exception e) when(e is ArgumentException or FormatException or InvalidOperationException) { reply=new(false,e.Message); }
                await Wire.Write(pipe,reply,timeout.Token); }
                _ = await pipe.ReadAsync(new byte[1],timeout.Token);
            }
            catch(Exception e) when(e is OperationCanceledException or IOException or System.Text.Json.JsonException or InvalidDataException) { }
            catch(Exception e) { Environment.FailFast("FocusLock request failed",e); }
        }
    }
    protected override void OnShutdown()=>OnStop();
    protected override void OnStop()
    {
        stop?.Cancel(); workers?.Wait(TimeSpan.FromSeconds(12));
        lock(gate) engine?.Dispose();
        stop?.Dispose();
    }
}





