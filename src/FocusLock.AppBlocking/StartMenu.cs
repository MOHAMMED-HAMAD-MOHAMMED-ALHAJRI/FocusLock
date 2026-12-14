using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace FocusLock.AppBlocking;
internal static class StartMenu
{
    internal static void Collect(IDictionary<string,string> paths,IDictionary<string,string> logos)
    {
        object? shell=null,folder=null,items=null;
        try
        {
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application",true)!);
            folder=((dynamic)shell!).NameSpace("shell:AppsFolder");
            if(folder==null)return;
            items=((dynamic)folder).Items();
            foreach(dynamic item in (dynamic)items)
            try
            {
                string? path=item.ExtendedProperty("System.Link.TargetParsingPath") as string;
                if(string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    string? root=item.ExtendedProperty("System.AppUserModel.PackageInstallPath") as string;
                    string? id=item.ExtendedProperty("System.AppUserModel.ID") as string;
                    if(root==null || id==null || !id.Contains('!'))continue;
                    string manifest=Path.Combine(root,"AppxManifest.xml");
                    if(!File.Exists(manifest))continue;
                    var app=XDocument.Load(manifest).Descendants().FirstOrDefault(x=>x.Name.LocalName=="Application" && (string?)x.Attribute("Id")==id.Split('!')[^1]);
                    var executable=(string?)app?.Attribute("Executable");
                    if(executable==null)continue;
                    path=Path.GetFullPath(Path.Combine(root,executable));
                    string? logo=(string?)app?.Descendants().FirstOrDefault(e=>e.Name.LocalName=="VisualElements")?.Attribute("Square44x44Logo");
                    if(!string.IsNullOrWhiteSpace(logo))
                    {
                        var asset=Path.GetFullPath(Path.Combine(root,logo));
                        var directory=Path.GetDirectoryName(asset);
                        if(directory!=null && asset.StartsWith(Path.TrimEndingDirectorySeparator(root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) && Directory.Exists(directory))
                        {
                            var selected=File.Exists(asset)?asset:Directory.EnumerateFiles(directory,Path.GetFileNameWithoutExtension(asset)+".*.png")
                                .OrderByDescending(p=>p.Contains("targetsize-32",StringComparison.OrdinalIgnoreCase))
                                .ThenByDescending(p=>p.Contains("scale-100",StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
                            if(selected!=null)logos[path]=selected;
                        }
                    }
                }
                if(path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) && File.Exists(path) && Applications.SafeTarget(path,true))paths[Path.GetFullPath(path)]=(string)item.Name;
            }
            catch(Exception e) when(e is COMException or IOException or UnauthorizedAccessException or System.Xml.XmlException) { }
            finally { if(Marshal.IsComObject(item))Marshal.ReleaseComObject(item); }
        }
        catch(COMException) { }
        finally
        {
            foreach(var obj in new[]{items,folder,shell})if(obj!=null && Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);
        }
    }
}



