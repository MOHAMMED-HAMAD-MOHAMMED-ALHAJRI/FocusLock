using System;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
namespace FocusLock.Core;
public static class Client
{
    [DllImport("advapi32",CharSet=CharSet.Unicode)] private static extern IntPtr OpenSCManager(string? machine,string? database,uint access);
    [DllImport("advapi32",CharSet=CharSet.Unicode)] private static extern IntPtr OpenService(IntPtr manager,string name,uint access);
    [DllImport("advapi32")] private static extern bool QueryServiceStatusEx(IntPtr service,int info,[Out] uint[] status,uint size,out uint needed);
    [DllImport("advapi32")] private static extern bool CloseServiceHandle(IntPtr handle);
    [DllImport("kernel32")] private static extern bool GetNamedPipeServerProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe,out uint pid);
    private static bool Trusted(NamedPipeClientStream pipe)
    {
        var manager=OpenSCManager(null,null,1);
        var service=OpenService(manager,"FocusLockService",4);
        try
        {
            var status=new uint[9];
            return service!=IntPtr.Zero && QueryServiceStatusEx(service,0,status,36,out _) &&
                GetNamedPipeServerProcessId(pipe.SafePipeHandle,out uint pid) && pid!=0 && pid==status[7];
        }
        finally { if(service!=IntPtr.Zero) CloseServiceHandle(service); if(manager!=IntPtr.Zero) CloseServiceHandle(manager); }
    }
    public static async Task<Reply> Send(Request request)
    {
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var pipe=new NamedPipeClientStream(".",Wire.Pipe,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
        await pipe.ConnectAsync(1500,timeout.Token);
        if(!Trusted(pipe)) throw new UnauthorizedAccessException("Service identity verification failed.");
        await Wire.Write(pipe,request,timeout.Token);
        return await Wire.Read<Reply>(pipe,timeout.Token);
    }
}
