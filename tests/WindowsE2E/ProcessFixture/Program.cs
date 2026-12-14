using System;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if(Array.IndexOf(args,"--late-window")<0){Thread.Sleep(TimeSpan.FromMinutes(1));return;}
        Thread.Sleep(1200);
        using var form=new Form{Text="FocusLock close test",StartPosition=FormStartPosition.Manual,Left=-15000,Top=-15000};
        form.HandleCreated+=(_,_)=>Console.WriteLine("window-created");
        Application.Run(form);
    }
}
