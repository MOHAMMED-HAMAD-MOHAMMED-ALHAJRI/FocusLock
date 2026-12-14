using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FocusLock.Core;
using FocusLock.Storage;
using FocusLock.Service;
using Xunit;
public class EngineTests : IDisposable
{
    private readonly string directory=Path.Combine(Path.GetTempPath(),"FocusLockTests",Guid.NewGuid().ToString("N"));
    private Engine Open()=>new(directory,System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value);
    public void Dispose(){if(Directory.Exists(directory))Directory.Delete(directory,true);}
    [Fact] public void StrictSessionSurvivesEngineRestartAndRecoveryRotates()
    {
        string key;
        using(var engine=Open())
        {
            key=engine.Handle(new("enroll","416308")).Key!;
            engine.Handle(new("start","416308",Minutes:120,Strict:true));
            Assert.Throws<ArgumentException>(()=>engine.Handle(new("stop","416308")));
        }
        using var reopened=Open();
        var view=reopened.Handle(new("status")).View!;
        Assert.True(view.Strict); Assert.InRange(view.Seconds,7100,7200);
        var recovered=reopened.Handle(new("recover",key,Replacement:"524077"));
        Assert.Equal(0,recovered.View!.Seconds); Assert.NotEqual(key,recovered.Key);
        Assert.Throws<ArgumentException>(()=>reopened.Handle(new("recover",key,Replacement:"110022")));
    }
    [Fact] public void FailedAuthDelayPersists()
    {
        using(var engine=Open())
        {engine.Handle(new("enroll","416308")); Assert.Throws<ArgumentException>(()=>engine.Handle(new("start","000000")));}
        using var restarted=Open();
        Assert.Contains("Retry",Assert.Throws<ArgumentException>(()=>restarted.Handle(new("start","416308"))).Message);
    }
    [Fact] public void NormalSessionAllowsPinStop()
    {
        using var engine=Open();
        engine.Handle(new("enroll","416308"));engine.Handle(new("start","416308",Minutes:2));
        Assert.Equal(1,engine.Handle(new("stop","416308")).View!.Interrupted);
    }
    [Fact] public void MissingOrDamagedStorageDoesNotResurrectSession()
    {
        var store=new Vault(directory);store.Load();
        store.Save(new State{Session=Session.Start(2,true,Policy.Empty(),DateTimeOffset.UtcNow)});
        var file=Path.Combine(directory,"session.db"); File.Delete(file);
        Assert.Throws<IOException>(()=>store.Save(new State()));
        Assert.Null(store.Load().Session);
        File.WriteAllBytes(file,new byte[500]);
        Assert.Throws<Microsoft.Data.Sqlite.SqliteException>(()=>store.Load());
    }
    [Fact] public async Task WireRoundTripAndSizeLimit()
    {
        using var stream=new MemoryStream();
        var source=new Request("status");
        await Wire.Write(stream,source,CancellationToken.None);stream.Position=0;
        Assert.Equal(source,await Wire.Read<Request>(stream,CancellationToken.None));
        using var malformed=new MemoryStream(BitConverter.GetBytes(int.MaxValue));
        await Assert.ThrowsAsync<InvalidDataException>(()=>Wire.Read<Request>(malformed,CancellationToken.None));
    }
}
