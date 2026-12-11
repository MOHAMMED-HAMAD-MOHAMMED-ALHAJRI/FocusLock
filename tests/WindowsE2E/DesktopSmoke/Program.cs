using System;
using System.Windows;
using System.Windows.Controls;
using FocusLock.Desktop;

internal static class Program
{
    [STAThread] private static void Main()
    {
        var paths=System.Linq.Enumerable.ToArray(FocusLock.AppBlocking.Applications.Catalog());
        if(paths.Length==0) throw new InvalidOperationException("Empty application catalog");
        Console.WriteLine($"PASS {paths.Length} available executable paths discovered");
        var application=new Application();
        var window=new MainWindow();
        var navigation=(StackPanel)window.FindName("Navigation");
        if(navigation.Children.Count!=9) throw new InvalidOperationException("Missing page");
        for(int language=0;language<2;language++)
        {
            for(int i=0;i<9;i++)
            {
                var button=(Button)navigation.Children[i];
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.Measure(new Size(1050,740));window.Arrange(new Rect(0,0,1050,740));window.UpdateLayout();
                if(((StackPanel)window.FindName("Body")).Children.Count==0) throw new InvalidOperationException("Empty page");
            }
            var selectors=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.OfType<ComboBox>(((StackPanel)window.FindName("Body")).Children));
            if(selectors.Length!=2) throw new InvalidOperationException("Missing appearance controls");
            selectors[0].SelectedIndex=1-selectors[0].SelectedIndex;
            var theme=System.Linq.Enumerable.Last(System.Linq.Enumerable.OfType<ComboBox>(((StackPanel)window.FindName("Body")).Children)); theme.SelectedIndex=1-theme.SelectedIndex;
        }
        window.Close();application.Shutdown();
        Console.WriteLine("PASS 9 WPF pages in both languages and themes");
    }
}




