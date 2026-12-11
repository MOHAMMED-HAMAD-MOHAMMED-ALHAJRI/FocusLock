using System;
using System.Collections.Generic;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using FocusLock.AppBlocking;
using FocusLock.Core;
namespace FocusLock.Desktop;
internal static class CloseAgent
{
    internal static async Task Run()
    {
        using var mutex=new Mutex(false,@"Local\FocusLock.GracefulClose",out var first);
        if(!first) return;
        using var identity=WindowsIdentity.GetCurrent();
        var sid=identity.User!.Value;
        Dictionary<(int,long),Applications.CloseAttempt> attempts=[];
        while(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\FocusLock Ultimate","Owner",null) as string == sid)
        {
            try
            {
                var view=(await Client.Send(new("status"))).View;
                if(view is { Seconds: >0 }) Applications.Sweep(view.Policy with { Force=false },sid,attempts);
                else attempts.Clear();
                await Task.Delay(1000);
            }
            catch { await Task.Delay(5000); }
        }
    }
}


