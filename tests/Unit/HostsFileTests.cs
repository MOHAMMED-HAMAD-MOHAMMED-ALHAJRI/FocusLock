using System;
using System.IO;
using System.Linq;
using FocusLock.NetworkBlocking;
using Xunit;

public class HostsFileTests
{
    [Fact] public void ExpandsCommonSubdomains()
    {
        var names=HostsFile.Names(["youtube.com"],[]);
        Assert.Equal(new[]{"youtube.com","www.youtube.com","m.youtube.com","mobile.youtube.com"},names);
        Assert.Equal(new[]{"reddit.com","www.reddit.com","m.reddit.com","mobile.reddit.com"},HostsFile.Names(["www.reddit.com"],[]));
    }
    [Fact] public void LeavesDomainsWithLessonsToTheExtension()
    {
        var names=HostsFile.Names(["youtube.com","tiktok.com"],["https://www.youtube.com/watch?v=study"]);
        Assert.DoesNotContain(names,n=>n.Contains("youtube"));
        Assert.Contains("tiktok.com",names);
        Assert.Empty(HostsFile.Names(["www.youtube.com"],["https://youtube.com/watch?v=study"]));
    }
    [Fact] public void KeepsUserLinesAndReplacesOnlyOwnBlock()
    {
        const string user="# Copyright\r\n127.0.0.1 dev.local\r\n";
        var first=HostsFile.Render(user,["a.com"]);
        Assert.StartsWith("# Copyright\r\n127.0.0.1 dev.local\r\n\r\n"+HostsFile.Begin,first);
        Assert.Contains("0.0.0.0 a.com\r\n:: a.com\r\n",first);
        var second=HostsFile.Render(first,["b.com"]);
        Assert.DoesNotContain("a.com",second);
        Assert.Equal(1,second.Split(HostsFile.Begin).Length-1);
        Assert.Equal("# Copyright\r\n127.0.0.1 dev.local\r\n",HostsFile.Render(second,[]));
    }
    [Fact] public void ApplyIsIdempotentOnDisk()
    {
        var path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"127.0.0.1 localhost\n");
            Assert.True(HostsFile.Apply(["x.com"],path));
            Assert.False(HostsFile.Apply(["x.com"],path));
            Assert.True(HostsFile.Apply([],path));
            Assert.DoesNotContain("FocusLock",File.ReadAllText(path));
        }
        finally { File.Delete(path); }
    }
}
