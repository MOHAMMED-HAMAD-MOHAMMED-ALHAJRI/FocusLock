using System;
using System.IO;
namespace FocusLock.Service;
internal sealed class Journal(string directory)
{
    internal void Record(string message)
    {
        try
        {
            string path=Path.Combine(directory,"events.log");
            if(File.Exists(path) && new FileInfo(path).Length>256*1024)
                File.Move(path,Path.Combine(directory,"events.previous.log"),true);
            File.AppendAllText(path,DateTimeOffset.UtcNow.ToString("O")+" "+message+Environment.NewLine);
        }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
    }
}
