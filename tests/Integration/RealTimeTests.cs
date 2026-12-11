using System;
using System.IO;
using System.Threading.Tasks;
using FocusLock.Core;
using FocusLock.Service;
using Xunit;
public class RealTimeTests
{
    [Fact] public async Task TwoMinuteSessionReleasesAutomatically()
    {
        string directory=Path.Combine(Path.GetTempPath(),"FocusLockTests",Guid.NewGuid().ToString("N"));
        try
        {
            using var engine=new Engine(directory,System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value);
            engine.Handle(new("enroll","762901"));
            var started=engine.Handle(new("start","762901",Minutes:2,Strict:true)).View!;
            Assert.Equal(120,started.Seconds);
            for(int i=0;i<24;i++){await Task.Delay(5000);engine.Tick();}
            var ended=engine.Handle(new("status")).View!;
            Assert.Equal(0,ended.Seconds);Assert.Equal(1,ended.Completed);
        }
        finally{if(Directory.Exists(directory))Directory.Delete(directory,true);}
    }
}
