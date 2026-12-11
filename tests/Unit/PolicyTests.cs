using System;
using FocusLock.Core;
using FocusLock.AppBlocking;
using FocusLock.Security;
using Xunit;

public class PolicyTests
{
    private sealed class Clock : TimeProvider
    {
        public long Tick;
        public override long TimestampFrequency=>1;
        public override long GetTimestamp()=>Tick;
    }
    [Theory][InlineData(2)][InlineData(120)]
    public void SimulatedExpiry(int minutes)
    {
        var fake=new Clock();
        var now=DateTimeOffset.UtcNow;
        var session=Session.Start(minutes,true,Policy.Empty(),now);
        var countdown=new Countdown(session.Seconds,fake);
        fake.Tick=minutes*60-1; Assert.Equal(1,countdown.Remaining);
        fake.Tick+=1; Assert.Equal(0,countdown.Remaining);
        Assert.Equal(0,session.Restore(now.AddMinutes(minutes)));
    }
    [Fact] public void BackwardClockOnRestartReleases()
    {
        var now=DateTimeOffset.UtcNow;
        Assert.Equal(0,Session.Start(120,true,Policy.Empty(),now).Restore(now.AddMinutes(-5)));
    }
    [Fact] public void RestoreSubtractsDowntime()
    {
        var now=DateTimeOffset.UtcNow;
        Assert.Equal(90,Session.Start(2,true,Policy.Empty(),now).Restore(now.AddSeconds(30)));
    }
    [Theory][InlineData("WINWORD.EXE")][InlineData("AcroRd32.exe")][InlineData("Taskmgr.exe")][InlineData("nvda.exe")][InlineData("msedge.exe")]
    public void ProtectedApplications(string name)=>Assert.False(Applications.SafeTarget(@"C:\Apps\"+name));
    [Fact] public void SignedUpdateCanMove()
    {
        var old=new AppRule(@"C:\Apps\old\Discord.exe","Discord.exe","001","CN=Example");
        Assert.True(Applications.Matches(old,old with{Path=@"C:\Apps\new\Discord.exe",Signer="002"}));
        Assert.False(Applications.Matches(old,new(@"C:\Other\Discord.exe","Discord.exe")));
        Assert.False(Applications.Matches(old,old with{Path=@"C:\Apps\study.exe",Name="study.exe"}));
    }
    [Theory][InlineData("HTTP://youtube.com")][InlineData("youtube.com/path")][InlineData("*")]
    public void RejectMalformedDomains(string domain)=>Assert.ThrowsAny<ArgumentException>(()=>Policy.Domain(domain));
    [Fact] public void ScanExcludesSystemComponentsButKeepsWindowsStoreGames()
    {
        var root=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        Assert.False(Applications.SafeTarget(System.IO.Path.Combine(root,@"Windows Defender\MpCmdRun.exe")));
        Assert.False(Applications.SafeTarget(System.IO.Path.Combine(root,@"WindowsApps\Microsoft.SecHealthUI_1.0\SecHealthUI.exe")));
        Assert.True(Applications.SafeTarget(System.IO.Path.Combine(root,@"WindowsApps\Microsoft.MinecraftLauncher_1.0\Launcher.exe")));
    }
    [Fact] public void ExplicitRuleModesKeepTheirBoundaries()
    {
        var rule=new AppRule(@"C:\Apps\Tool.exe","Tool.exe","old","Signing Co");
        var moved=rule with {Path=@"C:\Next\Tool.exe",Signer="new"};
        Assert.True(Applications.Matches(rule with{Match="Publisher"},moved));
        Assert.False(Applications.Matches(rule with{Match="Signer"},moved));
        Assert.False(Applications.Matches(rule with{Match="Path"},moved));
        Assert.True(Applications.Matches(rule with{Match="Name"},moved with{Publisher=null,Signer=null}));
    }
    [Fact] public void HashesUseUniqueSalt()
    {
        var a=Secrets.Hash("735491");var b=Secrets.Hash("735491");
        Assert.NotEqual(a,b);Assert.True(Secrets.Verify("735491",a));Assert.False(Secrets.Verify("123456",a));
    }
    [Theory][InlineData("12345",false)][InlineData("123456",true)][InlineData("1234567890123",false)][InlineData("study quietly",true)]
    public void PasswordRules(string input,bool valid)=>Assert.Equal(valid,Secrets.Valid(input));
}


