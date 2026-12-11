using System;
using System.Runtime.InteropServices;

namespace FocusLock.AppBlocking;
internal static class Trust
{
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    private struct FileInfo { public uint Size; [MarshalAs(UnmanagedType.LPWStr)] public string Path; public IntPtr Handle,Subject; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Data
    {
        public uint Size; public IntPtr Policy,Sip; public uint UI,Revocation,Choice; public IntPtr File;
        public uint Action; public IntPtr State,Url; public uint Flags,Context; public IntPtr Signature;
    }
    [DllImport("wintrust",ExactSpelling=true)]
    private static extern int WinVerifyTrust(IntPtr window,ref Guid action,ref Data data);
    [DllImport("wintrust")] private static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
    [DllImport("wintrust")] private static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr data,uint index,bool counter,uint counterIndex);
    [DllImport("wintrust")] private static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer,uint index);
    internal static System.Security.Cryptography.X509Certificates.X509Certificate2? Signer(string path)
    {
        var file = new FileInfo { Size=(uint)Marshal.SizeOf<FileInfo>(),Path=path };
        var ptr = Marshal.AllocHGlobal((int)file.Size);
        Marshal.StructureToPtr(file,ptr,false);
        try
        {
            var data = new Data { Size=(uint)Marshal.SizeOf<Data>(), UI=2,Choice=1,File=ptr,Flags=0x1000,Action=1 };
            var id = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            try
            {
                if(WinVerifyTrust(new IntPtr(-1),ref id,ref data)!=0) return null;
                var provider=WTHelperProvDataFromStateData(data.State);
                var signer=provider==IntPtr.Zero?IntPtr.Zero:WTHelperGetProvSignerFromChain(provider,0,false,0);
                var cert=signer==IntPtr.Zero?IntPtr.Zero:WTHelperGetProvCertFromChain(signer,0);
                if(cert==IntPtr.Zero) return null;
                var context=Marshal.ReadIntPtr(cert,IntPtr.Size);
                if(context==IntPtr.Zero) return null;
                return new System.Security.Cryptography.X509Certificates.X509Certificate2(context);
            }
            finally { data.Action=2; WinVerifyTrust(new IntPtr(-1),ref id,ref data); }
        }
        finally { Marshal.DestroyStructure<FileInfo>(ptr); Marshal.FreeHGlobal(ptr); }
    }
}

