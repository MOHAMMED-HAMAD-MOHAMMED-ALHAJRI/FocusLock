using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading.Tasks;
using FocusLock.AppBlocking;
using FocusLock.Core;
using Xunit;
public class ProcessTests
{
    [Fact] public async Task AppOpenedDuringSessionIsKilledOnFirstLaunchAndRelaunch()
    {
        var dir=Path.Combine(Path.GetTempPath(),"FocusLockTests",Guid.NewGuid().ToString("N"));
        var file=Path.Combine(AppContext.BaseDirectory,"fixture","FocusLock.ProcessProbe.exe");
        using var identity=WindowsIdentity.GetCurrent();
        try
        {
            using var engine=new FocusLock.Service.Engine(dir,identity.User!.Value);
            engine.Handle(new("enroll","682947"));
            var policy=Policy.Empty() with {BlockApps=[new(file,Path.GetFileName(file))],Force=false};
            var started=engine.Handle(new("save-start","682947",policy,Minutes:2)).View!;
            Assert.InRange(started.Seconds,119,120);
            for(int run=0;run<2;run++)
            {
                using var proc=Process.Start(new ProcessStartInfo(file,"--late-window"){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true})!;
                try
                {
                    await Task.Delay(250);
                    for(int tick=0;tick<10 && !proc.HasExited;tick++)
                    {
                        engine.Tick(); engine.Enforce(engine.Snapshot());
                        await Task.Delay(100);
                    }
                    Assert.True(proc.WaitForExit(3000),"a blocked app opened during the session must not survive");
                }
                finally{if(!proc.HasExited){proc.Kill();proc.WaitForExit();}}
            }
            Assert.Single(engine.Handle(new("stop","682947")).View!.Policy.BlockApps);
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    [Fact] public async Task ExistingAndRelaunchedExecutableCloseWhileAllowedSurvives()
    {
        var file=Path.Combine(AppContext.BaseDirectory,"fixture","FocusLock.ProcessProbe.exe");
        var rule=new AppRule(file,Path.GetFileName(file));
        var policy=Policy.Empty() with {BlockApps=[rule],Force=true};
        using var identity=WindowsIdentity.GetCurrent();
        var sid=identity.User!.Value;
        {
            for(int run=0;run<2;run++)
            {
                using var process=Process.Start(new ProcessStartInfo(file){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true})!;
                try
                {
                    await Task.Delay(250);
                    Dictionary<(int,long),Applications.CloseAttempt> closing=[];
                    Applications.Sweep(policy with{AllowApps=[rule]},sid,closing,escalate:true);
                    Assert.False(process.HasExited); Assert.Empty(closing);
                    Applications.Sweep(policy,sid,closing,escalate:false);Assert.Single(closing);
                    await Task.Delay(5100);Applications.Sweep(policy,sid,closing,escalate:false);
                    Assert.False(process.HasExited,"the desktop close agent never kills");
                    Applications.Sweep(policy,sid,closing,escalate:true);
                    Assert.True(process.WaitForExit(3000));
                }
                finally{if(!process.HasExited){process.Kill();process.WaitForExit();}}
            }
        }

    }

    [Fact] public async Task TrayAppIgnoringCloseIsKilledAfterGraceWithoutForce()
    {
        var file=Path.Combine(AppContext.BaseDirectory,"fixture","FocusLock.ProcessProbe.exe");
        var policy=Policy.Empty() with {BlockApps=[new(file,Path.GetFileName(file))],Force=false};
        using var identity=WindowsIdentity.GetCurrent();
        using var process=Process.Start(new ProcessStartInfo(file){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true})!;
        try
        {
            await Task.Delay(250);
            Dictionary<(int,long),Applications.CloseAttempt> closing=[];
            var sessionStart=DateTime.UtcNow;
            Applications.Sweep(policy,identity.User!.Value,closing,escalate:true,freshSince:sessionStart);
            Assert.False(process.HasExited,"an app open before the session gets a grace period");
            closing[closing.Keys.Single()]=closing.Values.Single() with {FirstSeen=Environment.TickCount64-16000};
            Applications.Sweep(policy,identity.User!.Value,closing,escalate:true,freshSince:sessionStart);
            Assert.True(process.WaitForExit(3000));
        }
        finally{if(!process.HasExited){process.Kill();process.WaitForExit();}}
    }
    [Fact] public void SignatureCheckIsCachedPerFileVersion()
    {
        var file=Path.Combine(AppContext.BaseDirectory,"fixture","FocusLock.ProcessProbe.exe");
        Assert.Same(Applications.Describe(file),Applications.Describe(file));
    }
}
