using System;
using System.Net;
using System.Linq;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace FocusLock.NetworkBlocking;
public sealed class NetworkPolicy : IDisposable
{
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    private struct Display { public string Name; public string? Description; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Session { public Guid Key; public Display Display; public uint Flags,Timeout,Pid; public IntPtr Sid,User; public int Kernel; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Value { public uint Type; public IntPtr Data; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Blob { public uint Size; public IntPtr Data; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Condition { public Guid Key; public uint Match; public Value Value; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Action { public uint Type; public Guid Key; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Filter
    {
        public Guid Key; public Display Display; public uint Flags; public IntPtr Provider; public Blob ProviderData;
        public Guid Layer,Sublayer; public Value Weight; public uint Count; public IntPtr Conditions; public Action Action;
        public ulong Context1,Context2; public IntPtr Reserved; public ulong Id; public Value Effective;
    }
    [DllImport("fwpuclnt",CharSet=CharSet.Unicode)]
    private static extern uint FwpmEngineOpen0(string? server,uint auth,IntPtr identity,ref Session session,out IntPtr engine);
    [DllImport("fwpuclnt")] private static extern uint FwpmEngineClose0(IntPtr engine);
    [DllImport("fwpuclnt")] private static extern uint FwpmFilterAdd0(IntPtr engine,ref Filter filter,IntPtr sd,out ulong id);
    [DllImport("fwpuclnt")] private static extern uint FwpmTransactionBegin0(IntPtr engine,uint flags);
    [DllImport("fwpuclnt")] private static extern uint FwpmTransactionCommit0(IntPtr engine);
    private IntPtr handle;
    private static void Check(uint code)
    {
        if (code!=0) throw new InvalidOperationException($"WFP 0x{code:X8}");
    }
    public void Apply(string[] addresses, string owner)
    {
        if (addresses.Length==0) { Dispose(); return; }
        var session = new Session { Display=new Display { Name="FocusLock" }, Flags=1,Timeout=2000 };
        Check(FwpmEngineOpen0(null,10,IntPtr.Zero,ref session,out var next));
        try
        {
            Check(FwpmTransactionBegin0(next,0));
            foreach (var address in addresses.Distinct()) Add(next,IPAddress.Parse(address),owner);
            Check(FwpmTransactionCommit0(next));
            Dispose();
            handle=next;
        }
        catch { FwpmEngineClose0(next); throw; }
    }
    private static void Add(IntPtr engine,IPAddress ip,string owner)
    {
        var sid = new SecurityIdentifier(owner);
        var descriptor = new RawSecurityDescriptor("D:(A;;0x1;;;"+sid.Value+")");
        var bytes = new byte[descriptor.BinaryLength];
        descriptor.GetBinaryForm(bytes,0);
        var addr=ip.GetAddressBytes();
        bool v4=addr.Length==4;
        var sd=Marshal.AllocHGlobal(bytes.Length);
        var blob=Marshal.AllocHGlobal(Marshal.SizeOf<Blob>());
        var address=Marshal.AllocHGlobal(16);
        var cond=Marshal.AllocHGlobal(2*Marshal.SizeOf<Condition>());
        try
        {
            Marshal.Copy(bytes,0,sd,bytes.Length);
            Marshal.StructureToPtr(new Blob{Size=(uint)bytes.Length,Data=sd},blob,false);
            Marshal.Copy(addr,0,address,addr.Length);
            Marshal.StructureToPtr(new Condition { Key=new("b235ae9a-1d64-49b8-a44c-5ff3d9095045"),
                Value=new Value { Type=v4?3u:11u,Data=v4?(IntPtr)(long)BinaryPrimitives.ReadUInt32BigEndian(addr):address } },cond,false);
            Marshal.StructureToPtr(new Condition { Key=new("af043a0a-b34d-4f86-979c-c90371af6e66"),
                Value=new Value { Type=14,Data=blob } },cond+Marshal.SizeOf<Condition>(),false);
            var filter=new Filter { Display=new Display { Name="FocusLock • remote IP" },
                Layer=new(v4?"c38d57d1-05a7-4c33-904f-7fbceee60e82":"4a72393b-319f-44bc-84c3-ba54dcb3b6b4"),
                Count=2,Conditions=cond,Action=new Action { Type=0x1001 } };
            Check(FwpmFilterAdd0(engine,ref filter,IntPtr.Zero,out _));
        }
        finally { Marshal.FreeHGlobal(cond); Marshal.FreeHGlobal(address); Marshal.FreeHGlobal(blob); Marshal.FreeHGlobal(sd); }
    }
    public static string Firewall()
    {
        var type=Type.GetTypeFromProgID("HNetCfg.FwPolicy2",true)!;
        dynamic policy=Activator.CreateInstance(type)!;
        try { return $"Firewall profiles {policy.CurrentProfileTypes}"; }
        finally { Marshal.FinalReleaseComObject(policy); }
    }
    public void Dispose() { if(handle!=IntPtr.Zero) { FwpmEngineClose0(handle); handle=IntPtr.Zero; } }
}
