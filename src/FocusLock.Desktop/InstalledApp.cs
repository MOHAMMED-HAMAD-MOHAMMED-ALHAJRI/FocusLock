using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FocusLock.AppBlocking;

namespace FocusLock.Desktop;

internal sealed record InstalledApp(string Name,string Path,ImageSource Icon)
{
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    private static extern uint ExtractIconEx(string file,int index,IntPtr[] large,IntPtr[]? small,uint count);
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    public static InstalledApp Create(Applications.Entry entry)
    {
        var source=ReadIcon(entry.IconPath,entry.IconIndex) ?? ReadIcon(entry.Path,0);
        return new(entry.Name,entry.Path,source??Fallback.Value);
    }

    private static readonly Lazy<ImageSource> Fallback=new(()=>Freeze(System.Drawing.SystemIcons.Application.Handle));
    private static BitmapSource Freeze(IntPtr handle)
    {
        var image=Imaging.CreateBitmapSourceFromHIcon(handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
        image.Freeze();
        return image;
    }

    private static ImageSource? ReadIcon(string file,int index)
    {
        if(!System.IO.Path.IsPathFullyQualified(file) || file.StartsWith(@"\\") || !File.Exists(file))return null;
        var handles=new IntPtr[1];
        try
        {
            if(System.IO.Path.GetExtension(file).Equals(".png",StringComparison.OrdinalIgnoreCase))
            {
                using var stream=File.OpenRead(file);
                var image=new BitmapImage();
                image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=40;image.StreamSource=stream;image.EndInit();image.Freeze();
                return image;
            }
            if(System.IO.Path.GetExtension(file).Equals(".ico",StringComparison.OrdinalIgnoreCase))
            {
                using var icon=new System.Drawing.Icon(file,32,32);
                return Freeze(icon.Handle);
            }
            return ExtractIconEx(file,index,handles,null,1)==1 && handles[0]!=IntPtr.Zero?Freeze(handles[0]):null;
        }
        catch(Exception e) when(e is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException or ExternalException or FileFormatException){return null;}
        finally{if(handles[0]!=IntPtr.Zero)DestroyIcon(handles[0]);}
    }
}

