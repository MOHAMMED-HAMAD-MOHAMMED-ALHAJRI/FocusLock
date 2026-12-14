
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using FocusLock.Core;
using FocusLock.AppBlocking;
using Forms=System.Windows.Forms;

namespace FocusLock.Desktop;
public partial class MainWindow : Window
{
    private readonly Workspace vm=new();

    private readonly System.Collections.ObjectModel.ObservableCollection<InstalledApp> discovered=[];
    private string? scanError;
    private bool scanning=true;
    private event System.Action? ScanChanged;
    private async Task ScanApplications()
    {
        scanning=true; scanError=null; ScanChanged?.Invoke();
        try
        {
            var paths=await Task.Run(()=>Applications.Discover().Select(InstalledApp.Create).ToArray());
            discovered.Clear();
            foreach(var path in paths) discovered.Add(path);
        }
        catch(Exception e){scanError=e.Message;}
        finally{scanning=false; ScanChanged?.Invoke();}
    }
    private readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
    private readonly Forms.NotifyIcon tray=new(){Text="FocusLock",Visible=false};
    private readonly System.Drawing.Icon trayIcon;
    private static readonly string[] NavigationIcons=["\uE80F","\uE916","\uECAA","\uE73E","\uE787","\uE9D9","\uE9CE","\uE946","\uE713"];
    private int page;
    private bool light,busy,polling;
    private readonly string[] en=["Dashboard","Start focus session","Block list","Allowed list","Schedule","Statistics","Diagnostics","About","Settings"];
    private readonly string[] ar=["الرئيسية","بدء جلسة تركيز","قائمة الحظر","قائمة السماح","الجدولة","الإحصاءات","التشخيص","حول البرنامج","الإعدادات"];
    private string L(string e,string a)=>vm.L(e,a);
    public MainWindow()
    {
        InitializeComponent(); DataContext=vm;
        var iconUri=new Uri("pack://application:,,,/FocusLock.Desktop;component/Assets/FocusLock.ico");
        using(var stream=Application.GetResourceStream(iconUri).Stream)
        using(var source=new System.Drawing.Icon(stream,Forms.SystemInformation.SmallIconSize))
            trayIcon=(System.Drawing.Icon)source.Clone();
        tray.Icon=trayIcon;
        tray.Visible=true;
        using(var settings=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\FocusLock\Appearance"))
        {
            vm.Arabic=(settings?.GetValue("Language") as string)!="en";
            light=(settings?.GetValue("Theme") as string)=="light";
        }
        ApplyTheme();
        tray.DoubleClick+=(_,_)=>{Show(); WindowState=WindowState.Normal; Activate();};
        StateChanged+=(_,_)=>{if(WindowState==WindowState.Minimized) Hide();};
        Closed+=(_,_)=>{timer.Stop(); tray.Dispose(); trayIcon.Dispose();};
        timer.Tick+=async (_,_)=>await Poll();
        Loaded+=async (_,_)=>{var scan=ScanApplications(); await Poll(); Draw(); timer.Start(); await scan;};
        Draw();
    }
    private async Task Poll()
    {
        if(busy||polling) return;
        polling=true;
        try
        {
            int prior=vm.State?.Seconds??0;
            bool offline=vm.State==null;
            await vm.Poll();
            if(offline!=(vm.State==null) || (page==0 && (prior>0)!=(vm.State?.Seconds>0))) Draw();
            if(prior>0 && vm.State?.Seconds==0) tray.ShowBalloonTip(4000,"FocusLock",L("Session ended","انتهت الجلسة"),Forms.ToolTipIcon.Info);
        }
        finally { polling=false; }
    }
    private void Appearance()
    {
        void Choice(string label,string[] options,int selected,System.Action<int> change)
        {
            Label(label);
            var box=new ComboBox{ItemsSource=options,SelectedIndex=selected,HorizontalAlignment=HorizontalAlignment.Stretch};
            System.Windows.Automation.AutomationProperties.SetName(box,label);
            box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex>=0)change(box.SelectedIndex);};
            Body.Children.Add(box);
        }
        Choice(L("Display language","لغة العرض"),["العربية","English"],vm.Arabic?0:1,i=>{vm.Arabic=i==0; SaveAppearance();Draw();});
        Choice(L("Appearance","المظهر"),[L("Dark","داكن"),L("Light","فاتح")],light?1:0,i=>{light=i==1;SaveAppearance();ApplyTheme();Draw();});
    }
    private void SaveAppearance()
    {
        using var settings=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\FocusLock\Appearance");
        settings.SetValue("Language",vm.Arabic?"ar":"en");
        settings.SetValue("Theme",light?"light":"dark");
    }
    private void ApplyTheme()
    {
        // Night: Najd after dark, green-black ground. Sand: daylight paper. The green rail stays in both.
        foreach(var (key,hex) in new[]{
            ("Surface",light?"#F5EFE3":"#0E1512"),("Panel",light?"#FFFCF6":"#152019"),("Hairline",light?"#E6DCC8":"#22332A"),
            ("FieldSurface",light?"#FFFFFF":"#1A2620"),("Outline",light?"#BFAF91":"#3A5246"),("Selection",light?"#DCEBDD":"#1F3D2E"),
            ("ScrollGrip",light?"#A89A80":"#4F6A5C"),("Ink",light?"#1C2620":"#EFEADF"),("Muted",light?"#56625A":"#A3B1A7"),
            ("Accent",light?"#0A6B3F":"#16844F"),("OnAccent","#FFFFFF"),("Link",light?"#0A6B3F":"#6FD3A0"),
            ("Rail",light?"#0A5C38":"#0A4D30"),("OnRail",light?"#F6F2E9":"#F3EFE6"),("OnRailMuted",light?"#BFD3C5":"#B9CDBF"),
            ("RailHover",light?"#0E6A42":"#0F5C3A"),("RailSelected",light?"#137A4D":"#136B44"),
            ("Gold",light?"#A8781F":"#D4A64A"),("SaduRed",light?"#A8412C":"#E0715A")})
        {
            var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); brush.Freeze(); Resources[key]=brush;
        }
        DarkTitleBar();
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    private void DarkTitleBar()
    {
        var handle=new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if(handle==IntPtr.Zero){SourceInitialized+=(_,_)=>DarkTitleBar(); return;}
        int on=light?0:1; DwmSetWindowAttribute(handle,20,ref on,sizeof(int));   // DWMWA_USE_IMMERSIVE_DARK_MODE
    }
    private void Go(int index){page=index; vm.Notice=""; ContentScroll.ScrollToTop(); Draw();}
    private void Draw()
    {
        FlowDirection=vm.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        var labels=vm.Arabic?ar:en;
        Navigation.Children.Clear(); Body.Children.Clear(); Heading.Text=labels[page];
        for(int i=0;i<labels.Length;i++)
        {
            int index=i;
            var row=new StackPanel{Orientation=Orientation.Horizontal};
            var glyph=new TextBlock{Text=NavigationIcons[i],FontFamily=(FontFamily)FindResource("Icons"),FontSize=16,Width=30,VerticalAlignment=VerticalAlignment.Center};
            if(i==page) glyph.SetResourceReference(TextBlock.ForegroundProperty,"Gold");
            row.Children.Add(glyph);
            row.Children.Add(new TextBlock{Text=labels[i],VerticalAlignment=VerticalAlignment.Center});
            var b=new Button{Content=row,Style=(Style)FindResource(i==page?"NavCurrent":"NavItem")};
            System.Windows.Automation.AutomationProperties.SetName(b,labels[i]);
            b.Click+=(_,_)=>Go(index); Navigation.Children.Add(b);
            if(i==5){var rule=new Border{Height=1,Margin=new Thickness(12,10,12,10),Opacity=.25}; rule.SetResourceReference(BackgroundProperty,"OnRail"); Navigation.Children.Add(rule);}
        }
        if(SystemParameters.ClientAreaAnimation) Body.BeginAnimation(OpacityProperty,new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(150)));
        switch(page)
        {
            case 0: Dashboard(); break;
            case 1: case 4: SessionForm(); break;
            case 2: case 3: PolicyForm(); break;
            case 5: Statistics(); break;
            
            case 6: Bound("Status",18); Bound("Diagnostics",15); Text(L("Extension status reflects recent contact with its native host. Enable private browsing in each browser’s extension settings.","تعرض الحالة آخر اتصال للإضافة. فعّل السماح في التصفح الخاص من إعدادات الإضافة في كل متصفح.")); break;
            case 8: Appearance(); Section(L("App PIN and recovery","رمز التطبيق والاستعادة")); Security(); break;
            case 7: Text(L("Local study sessions for Windows 11. Free and open source under GPL-3.0-or-later; license and source notices are included with the installation.","جلسات دراسة محلية على ويندوز 11. مجاني ومفتوح المصدر برخصة GPL-3.0-or-later، ويحتوي مجلد التثبيت على الرخصة وإشعارات المصدر.")); FeatureOverview(); break;
        }
        for(int i=1;i<Body.Children.Count;i++)
            if(Body.Children[i] is Control input && Body.Children[i-1] is TextBlock label)
                System.Windows.Automation.AutomationProperties.SetLabeledBy(input,label);
        vm.Refresh();
    }
    private void FeatureOverview()
    {
        Section(L("What FocusLock does","مميزات FocusLock"));
        var group=new StackPanel();
        Body.Children.Add(new Border{Child=group,Style=(Style)FindResource("Card"),Padding=new Thickness(22,6,22,12)});

        void Feature(string title,string description,params int[] destinations)
        {
            if(group.Children.Count>0)
            {
                var divider=new Border{Height=1,Opacity=0.35,Margin=new Thickness(0,10,0,0)};
                divider.SetResourceReference(BackgroundProperty,"Outline");
                group.Children.Add(divider);
            }
            group.Children.Add(new TextBlock{Text=title,FontSize=16,FontWeight=FontWeights.SemiBold,
                TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,4)});
            group.Children.Add(new TextBlock{Text=description,TextWrapping=TextWrapping.Wrap,LineHeight=24});
            var links=new WrapPanel();
            foreach(int destination in destinations)
            {
                string label=(vm.Arabic?ar:en)[destination];
                var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(label));
                link.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty,"Accent");
                link.Click+=(_,_)=>Go(destination);
                var text=new TextBlock{Margin=new Thickness(0,7,16,4)};
                text.Inlines.Add(link);
                links.Children.Add(text);
            }
            group.Children.Add(links);
        }

        Feature(L("Plan your study time","نظّم وقت الدراسة"),
            L("Pick a preset or custom duration, save a study template, or schedule a session for later. The timer keeps running when you close the window and resumes after a restart.",
              "اختر مدة جاهزة أو حدّدها بالدقائق، واحفظ إعداداتك في قالب أو جدول جلسة لوقت لاحق. يستمر المؤقت عند إغلاق النافذة ويستعيد الوقت المتبقي بعد إعادة تشغيل الجهاز."),1,4);
        Feature(L("Choose which apps to close","اختر التطبيقات التي تُغلق أثناء الدراسة"),
            L("Select an installed or running app, game or VPN client, or browse for its EXE. A blocked app opened during a session closes at once; one already open gets 15 seconds to save (5 with forced closure). You can import or export your lists.",
              "اختر تطبيقًا أو لعبة أو برنامج VPN من جهازك، أو حدّد ملف التشغيل. التطبيق المحظور الذي تفتحه أثناء الجلسة يُغلق فورًا، والمفتوح قبلها يأخذ 15 ثانية ليحفظ عملك (5 ثوانٍ مع الإنهاء الإجباري). يمكنك استيراد قوائمك أو تصديرها."),2);
        Feature(L("Block distractions and keep lectures available","احظر المشتتات واسمح بالمحاضرات"),
            L("The Chrome and Edge extensions block domains and subdomains, including in private windows when authorized. Allow a specific HTTPS lecture link or study app. For other apps, you can also block connections to specific IP addresses.",
              "تحظر إضافة Chrome أو Edge المواقع ونطاقاتها الفرعية، بما فيها النوافذ الخاصة عند منح الإذن. استثنِ رابط محاضرة محددًا أو تطبيقًا دراسيًا من قائمة السماح. ويمكنك حظر الاتصال بعناوين IP محددة خارج المتصفح."),2,3);
        Feature(L("Protect a session and recover access","احمِ جلستك واستعد الوصول عند الحاجة"),
            L("A PIN or password protects your lists and can end a normal session early. Strict mode requires your emergency recovery key to end early. Keep the key you receive during setup.",
              "يحمي الرمز السري أو كلمة المرور قوائمك ويتيح لك إنهاء الجلسة العادية مبكرًا. في الوضع الصارم يتطلب الإيقاف المبكر مفتاح الاستعادة الذي تحصل عليه عند الإعداد."),8);
        Feature(L("Review progress and check protection","تابع إنجازك وتحقق من الحماية"),
            L("See how many sessions you completed or ended early. Diagnostics shows the service, network filters and browser extension connections.",
              "تعرض الإحصاءات عدد الجلسات المكتملة والتي أنهيتها مبكرًا. ومن التشخيص يمكنك التحقق من اتصال الخدمة ومرشحات الشبكة وإضافات المتصفح."),5,6);
        Feature(L("Privacy and appearance","الخصوصية والمظهر"),
            L("FocusLock is free and open source. Your settings stay on this device, with no account, ads or browsing history collection. Choose Arabic or English and a light or dark theme in Settings.",
              "FocusLock مجاني ومفتوح المصدر. تُحفظ إعداداتك على جهازك دون حساب أو إعلانات أو جمع سجل التصفح. اختر العربية أو الإنجليزية والمظهر الفاتح أو الداكن من الإعدادات."),8,7);
    }

    private int quickMinutes=50;
    private bool quickStrict;
    private void Dashboard()
    {
        bool running=vm.Running;
        var card=new StackPanel();
        var status=new TextBlock{FontSize=14,FontWeight=FontWeights.SemiBold};
        status.SetBinding(TextBlock.TextProperty,new Binding("Status"));
        status.SetResourceReference(TextBlock.ForegroundProperty,running?"Gold":"Muted");
        card.Children.Add(status);
        var clock=new TextBlock{FontFamily=(FontFamily)FindResource("Numerals"),FontWeight=FontWeights.Light,FontSize=76,
            FlowDirection=FlowDirection.LeftToRight,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,2,0,0)};
        System.Windows.Documents.Typography.SetNumeralAlignment(clock,FontNumeralAlignment.Tabular);
        clock.SetBinding(TextBlock.TextProperty,new Binding("Timer"));
        System.Windows.Automation.AutomationProperties.SetName(clock,L("Time remaining","الوقت المتبقي"));
        if(!running) clock.SetResourceReference(TextBlock.ForegroundProperty,"Muted");
        card.Children.Add(clock);
        var ends=new TextBlock{FontSize=14,Margin=new Thickness(0,0,0,18)};
        ends.SetBinding(TextBlock.TextProperty,new Binding("EndsAt")); ends.SetResourceReference(TextBlock.ForegroundProperty,"Muted");
        card.Children.Add(ends);
        var band=new SaduBand{Height=30};
        band.SetBinding(SaduBand.ProgressProperty,new Binding("Progress"));
        System.Windows.Automation.AutomationProperties.SetName(band,L("Session progress","تقدّم الجلسة"));
        card.Children.Add(band);
        Body.Children.Add(new Border{Child=card,Style=(Style)FindResource("Card"),Padding=new Thickness(28,24,28,26)});

        if(running)
        {
            if(vm.State is {Strict:false}) { Action(L("End session early","إنهاء الجلسة مبكرًا"),async()=>await Send(new("stop"))); ((Button)((WrapPanel)Body.Children[^1]).Children[^1]).Style=(Style)FindResource("Danger"); }
            else Text(L("Strict session: only the emergency recovery key can end it early.","جلسة صارمة: لا يُنهيها مبكرًا إلا مفتاح الاستعادة."),14).SetResourceReference(TextBlock.ForegroundProperty,"Muted");
        }
        else
        {
            Section(L("Quick start","ابدأ بسرعة")).Margin=new Thickness(0,6,0,10);
            var chips=new WrapPanel();
            foreach(int minutes in new[]{25,50,90,120,180})
            {
                int m=minutes;
                var chip=new RadioButton{Style=(Style)FindResource("Chip"),GroupName="quick",IsChecked=m==quickMinutes,
                    Content=m<60?L($"{m} min",$"{m} دقيقة"):m%60==0?L($"{m/60} h",m==120?"ساعتان":m==60?"ساعة":$"{m/60} ساعات"):L($"{m/60.0:0.#} h",$"{m/60.0:0.#} ساعة")};
                if(m==90) chip.Content=L("1.5 h","ساعة ونصف");
                chip.Checked+=(_,_)=>quickMinutes=m;
                System.Windows.Automation.AutomationProperties.SetName(chip,chip.Content.ToString());
                chips.Children.Add(chip);
            }
            Body.Children.Add(chips);
            var strict=new CheckBox{Content=L("Strict mode · only the recovery key ends it early","وضع صارم · لا يُنهيه مبكرًا إلا مفتاح الاستعادة"),IsChecked=quickStrict,Foreground=Foreground,Margin=new Thickness(0,6,0,12)};
            strict.Click+=(_,_)=>quickStrict=strict.IsChecked==true;
            Body.Children.Add(strict);
            Action(L("Start focus session","ابدأ جلسة التركيز"),async()=>await Send(new("start",null,null,quickMinutes,quickStrict,L("Study","دراسة")))); EmphasizeLast();
            Button(L("More options","خيارات أكثر"),()=>Go(1));
        }

        var summary=new TextBlock{FontSize=14,Margin=new Thickness(0,22,0,0),TextWrapping=TextWrapping.Wrap};
        summary.SetResourceReference(TextBlock.ForegroundProperty,"Muted");
        summary.Inlines.Add(new System.Windows.Documents.Run{Text=vm.Counts});
        summary.Inlines.Add(new System.Windows.Documents.Run{Text="    "});
        var edit=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(L("Edit block list","تعديل قائمة الحظر")));
        edit.Click+=(_,_)=>Go(2); summary.Inlines.Add(edit);
        if(vm.State!=null) Body.Children.Add(summary);
    }
    private void Statistics()
    {
        var grid=new UniformGrid{Columns=2};
        foreach(var (value,label) in new[]{(vm.State?.Completed,L("Sessions completed","جلسات مكتملة")),(vm.State?.Interrupted,L("Ended early","أُنهيت مبكرًا"))})
        {
            var stack=new StackPanel();
            stack.Children.Add(new TextBlock{Text=value?.ToString()??"—",FontFamily=(FontFamily)FindResource("Numerals"),FontSize=48,FontWeight=FontWeights.Light});
            var caption=new TextBlock{Text=label,FontSize=14}; caption.SetResourceReference(TextBlock.ForegroundProperty,"Muted"); stack.Children.Add(caption);
            grid.Children.Add(stack);
        }
        Body.Children.Add(new Border{Child=grid,Style=(Style)FindResource("Card")});
        Text(L("Counted on this device only.","تُحسب على هذا الجهاز فقط."),14).SetResourceReference(TextBlock.ForegroundProperty,"Muted");
    }
    private TextBlock Text(string value,int size=15)
    {
        var text=new TextBlock {Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,8),LineHeight=size*1.55};
        Body.Children.Add(text); return text;
    }
    private TextBlock Label(string value)
    {
        var text=Text(value,13); text.Margin=new Thickness(0,14,0,6); text.FontWeight=FontWeights.SemiBold;
        text.SetResourceReference(TextBlock.ForegroundProperty,"Muted"); return text;
    }
    private TextBlock Section(string value)
    {
        var text=new TextBlock{Text=value,Style=(Style)FindResource("SectionHeading")};
        Body.Children.Add(text); return text;
    }
    private void Bound(string name,int size)=>Text("",size).SetBinding(TextBlock.TextProperty,new Binding(name));
    private TextBox Field(string label,string value="",bool multi=false)
    {
        Label(label); var input=new TextBox {Text=value,AcceptsReturn=multi,MinHeight=multi?82:42,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        System.Windows.Automation.AutomationProperties.SetName(input,label); Body.Children.Add(input); return input;
    }
    private PasswordBox Secret(string label)
    {
        Label(label); var input=new PasswordBox {MaxLength=128};
        System.Windows.Automation.AutomationProperties.SetName(input,label); Body.Children.Add(input); return input;
    }
    private void Button(string label,System.Action handler)
    {
        var b=new Button{Content=label,HorizontalAlignment=HorizontalAlignment.Left};
        b.Click+=(_,_)=>handler();
        var row=Body.Children.Count>0?Body.Children[Body.Children.Count-1] as WrapPanel:null;
        if(row==null){row=new WrapPanel{Margin=new Thickness(0,5,0,8)}; Body.Children.Add(row);}
        row.Children.Add(b);
    }
    private void EmphasizeLast()
    {
        var row=(WrapPanel)Body.Children[Body.Children.Count-1];
        var primary=(Button)row.Children[row.Children.Count-1];
        primary.Style=(Style)FindResource("Primary");
    }
    private void Action(string label,Func<Task> handler)
    {
        Button(label,async ()=>
        {
            if(busy)return;
            busy=true;
            try { await handler(); }
            catch(Exception e){vm.Notice=e is TimeoutException?L("Service unavailable. Check Diagnostics.","الخدمة غير متاحة. افتح التشخيص."):e.Message;}
            finally {busy=false;}
        });
    }
    private async Task Send(Request request)
    {
        if(request.Secret==null)
        {
            if(vm.State?.Enrolled==false){Go(8);vm.Notice=L("Set your app PIN first.","عيّن رمز التطبيق أولًا.");return;}
            var secret=PromptForPin();
            if(secret==null)return;
            request=request with {Secret=secret};
        }
        var reply=await vm.Send(request);
        if(reply.Key!=null)
        {
            var key=new TextBox{Text=reply.Key,IsReadOnly=true,Margin=new Thickness(15),VerticalAlignment=VerticalAlignment.Center};
            var window=new Window{Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Title=L("Save your emergency recovery key","احفظ مفتاح الاستعادة للطوارئ"),Content=key,Width=540,Height=130};
            window.ShowDialog();
        }
        if(request.Action is "start" or "save-start"){Go(0);vm.Notice=L("Blocking session started.","بدأت جلسة الحظر.");}
        else {Draw();vm.Notice=request.Action=="save"?L("List saved for your next session.","حُفظت القائمة للجلسة القادمة."):L("Saved","تم الحفظ");}
    }
    private string? PromptForPin()
    {
        var label=L("App PIN or password","رمز التطبيق أو كلمة المرور");
        var box=new PasswordBox{MaxLength=128};
        System.Windows.Automation.AutomationProperties.SetName(box,label);
        var confirm=new Button{Content=L("Confirm","تأكيد"),IsDefault=true};
        var cancel=new Button{Content=L("Cancel","إلغاء"),IsCancel=true};
        var buttons=new WrapPanel();buttons.Children.Add(confirm);buttons.Children.Add(cancel);
        var body=new StackPanel{Margin=new Thickness(20)};
        body.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,0,0,8)});
        body.Children.Add(box);body.Children.Add(buttons);
        var dialog=new Window{Owner=this,Width=360,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Title=label,Content=body,FlowDirection=FlowDirection,
            Background=Background,Foreground=Foreground,Resources=Resources,ShowInTaskbar=false};
        dialog.ContentRendered+=(_,_)=>box.Focus();confirm.Click+=(_,_)=>dialog.DialogResult=true;
        return dialog.ShowDialog()==true?box.Password:null;
    }
    private void Security()
    {
        var pin=Secret(L("PIN (6–12 digits) or password (10–128 characters)","رمز من 6 إلى 12 رقمًا أو كلمة مرور من 10 إلى 128 محرفًا"));
        if(vm.State?.Enrolled!=true) Action(L("Create credentials and recovery key","إنشاء الرمز ومفتاح الاستعادة"),async()=>await Send(new("enroll",pin.Password)));
        else
        {
            var replacement=Secret(L("New PIN or password","الرمز أو كلمة المرور الجديدة"));
            Action(L("Change password","تغيير الرمز"),async()=>await Send(new("password",pin.Password,Replacement:replacement.Password)));
            var recovery=Secret(L("Emergency recovery key","مفتاح الاستعادة للطوارئ"));
            Action(L("Recover access and end session","استعادة الوصول وإنهاء الجلسة"),async()=>await Send(new("recover",recovery.Password,Replacement:replacement.Password)));
        }
    }
    private void SessionForm()
    {
        var templates=vm.State?.Templates??[];
        var template=new ComboBox{ItemsSource=templates,DisplayMemberPath="Name"};
        Label(L("Saved templates","القوالب المحفوظة")); Body.Children.Add(template);
        var duration=new ComboBox{IsEditable=true,ItemsSource=new[]{25,50,90,120,180,240},Text="25"};
        Label(L("Duration in minutes","المدة بالدقائق")); Body.Children.Add(duration);
        var strict=new CheckBox{Content=L("Strict mode · emergency key required to end early","وضع صارم · يتطلب مفتاح الطوارئ للإيقاف المبكر"),Foreground=Foreground,Margin=new Thickness(0,12,0,8)};
        Body.Children.Add(strict);
        var name=Field(L("Template name","اسم القالب"),L("Study","دراسة"));
        template.SelectionChanged+=(_,_)=>{if(template.SelectedItem is Template t){name.Text=t.Name;duration.Text=t.Minutes.ToString();strict.IsChecked=t.Strict;}};

        Request Make(string action,DateTimeOffset? when=null)=>new(action,null,(template.SelectedItem as Template)?.Policy,int.Parse(duration.Text),strict.IsChecked==true,name.Text,when);
        if(page==1)
        {
            Action(L("Start focus session","بدء جلسة التركيز"),async()=>await Send(Make("start"))); EmphasizeLast();
            Action(L("Save template","حفظ القالب"),async()=>await Send(Make("template")));
        }
        else
        {
            var when=Field(L("Local date and time","التاريخ والوقت المحلي"),DateTime.Now.AddHours(1).ToString("g"));
            Text(vm.State?.Schedule?.When.ToLocalTime().ToString("g")??L("No session scheduled","لا توجد جلسة مجدولة"));
            Action(L("Schedule once","جدولة مرة واحدة"),async()=>await Send(Make("schedule",DateTimeOffset.Parse(when.Text)))); EmphasizeLast();
            Action(L("Remove schedule","إلغاء الجدولة"),async()=>await Send(new("unschedule")));
        }
    }
    private static List<string> Lines(TextBox input)=>input.Text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Distinct().ToList();
    private void PolicyForm()
    {
        var policy=vm.State?.Policy??Policy.Empty();
        bool allowed=page==3;
        var apps=new List<AppRule>(allowed?policy.AllowApps:policy.BlockApps);
        TextBox? domains=null,lessons=null,addresses=null; CheckBox? force=null;
        
        {
            var list=new ListBox{Height=125,DisplayMemberPath="Path",ItemsSource=apps};


            var modes=new[]{"Auto","Path","Name","Signer","Publisher"};
            var match=new ComboBox{ItemsSource=vm.Arabic?new[]{"تلقائي","المسار","اسم الملف التنفيذي","التوقيع والاسم","الناشر والاسم"}:new[]{"Automatic","Full path","Executable name","Signer and name","Publisher and name"},SelectedIndex=0};
            bool ConfirmBrowsers(IEnumerable<string> paths)=>allowed || !paths.Any(Applications.IsBrowser) ||
                MessageBox.Show(this,L("Block the entire selected browser, including lecture tabs?","هل تريد حظر المتصفح المحدد بالكامل، بما فيه تبويبات المحاضرات؟"),
                    L("Whole browser","حظر المتصفح بالكامل"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
            void Add(string path)
            {
                if(!ConfirmBrowsers([path]))return;
                if(!allowed&&!Applications.SafeTarget(path,true)) throw new InvalidOperationException(L("Protected application","تطبيق محمي"));
                var rule=Applications.Describe(path) with {Match=modes[match.SelectedIndex],WholeBrowser=!allowed && Applications.IsBrowser(path)};
                if((rule.Match=="Signer" && rule.Signer==null) || (rule.Match=="Publisher" && rule.Publisher==null))
                    throw new InvalidOperationException(L("No trusted signature on this file.","لا يحمل هذا الملف توقيعًا موثوقًا."));
                apps.RemoveAll(a=>string.Equals(a.Path,path,StringComparison.OrdinalIgnoreCase));
                apps.Add(rule); list.Items.Refresh();
            }
            Section(L("Installed applications","التطبيقات المثبّتة")).Margin=new Thickness(0,0,0,8);
            void Browse()=>Action(L("Browse for EXE","اختيار ملف EXE"),()=>{var picker=new Microsoft.Win32.OpenFileDialog{Filter="Applications|*.exe"};if(picker.ShowDialog(this)==true)Add(picker.FileName);return Task.CompletedTask;});
            var scanStatus=Text("",14);
            void ShowStatus()=>scanStatus.Text=scanning?L("Scanning applications…","جارٍ فحص التطبيقات…"):
                scanError!=null?L("Scan failed. You can browse for an EXE.","تعذّر الفحص. يمكنك اختيار ملف تشغيل يدويًا."):
                L($"{discovered.Count} apps found. Select one or more.",$"اكتُشف {discovered.Count} تطبيقًا. اختر تطبيقًا واحدًا أو أكثر.");
            ShowStatus();

            scanStatus.Loaded+=(_,_)=>{ScanChanged+=ShowStatus;ShowStatus();};
            scanStatus.Unloaded+=(_,_)=>ScanChanged-=ShowStatus;
            var search=Field(L("Search applications","بحث في التطبيقات"));
            var view=new ListCollectionView(discovered);
                        view.Filter=item=>item is InstalledApp app &&
                (app.Name.Contains(search.Text,StringComparison.OrdinalIgnoreCase) || app.Path.Contains(search.Text,StringComparison.OrdinalIgnoreCase));

            var catalog=new ListBox{Height=235,SelectionMode=SelectionMode.Multiple,ItemsSource=view,ItemTemplate=(DataTemplate)FindResource("CatalogItemTemplate")};
            System.Windows.Automation.AutomationProperties.SetName(catalog,L("Discovered applications","التطبيقات المكتشفة"));
            catalog.ItemContainerStyle=(Style)FindResource("InstalledRow");
            Body.Children.Add(catalog);
            search.TextChanged+=(_,_)=>view.Refresh();
            void SelectResults()=>Button(L("Select all results","تحديد كل النتائج"),()=>catalog.SelectAll());
            void ClearResults()=>Button(L("Clear selection","مسح التحديد"),()=>catalog.UnselectAll());
            async Task<bool> AddSelected()
            {
                var chosen=catalog.SelectedItems.Cast<InstalledApp>().ToArray();
                var targets=new List<string>();
                foreach(var app in chosen)
                {
                    var path=app.Path;
                    if(string.IsNullOrEmpty(path))
                    {
                        var picker=new Microsoft.Win32.OpenFileDialog{Filter="Applications|*.exe",Title=L("Choose the executable for ","اختر ملف تشغيل ")+app.Name};
                        if(picker.ShowDialog(this)!=true)return false;
                        path=picker.FileName;
                    }
                    if(!allowed && !Applications.SafeTarget(path,true))throw new InvalidOperationException(L("Protected application","تطبيق محمي"));
                    targets.Add(path);
                }
                var selected=targets.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                if(selected.Length==0)throw new InvalidOperationException(L("Select an application first.","حدّد تطبيقًا أولًا."));
                if(!ConfirmBrowsers(selected))return false;
                var mode=modes[match.SelectedIndex];
                var rules=await Task.Run(()=>selected.Select(path=>Applications.Describe(path) with {Match=mode,WholeBrowser=!allowed && Applications.IsBrowser(path)}).ToArray());
                if(rules.Any(r=>(mode=="Signer" && r.Signer==null)||(mode=="Publisher" && r.Publisher==null)))
                    throw new InvalidOperationException(L("Some files have no trusted signature. Choose full path or automatic matching.","بعض الملفات غير موقعة. اختر المطابقة التلقائية أو المسار."));
                var selectedPaths=selected.ToHashSet(StringComparer.OrdinalIgnoreCase);
                apps.RemoveAll(a=>selectedPaths.Contains(a.Path));apps.AddRange(rules);list.Items.Refresh();
                catalog.UnselectAll();
                return true;
            }
            if(!allowed)
            {
                force=new CheckBox{Foreground=Foreground,IsChecked=policy.Force,Content=L("Force close unresponsive or background apps after 5 seconds (unsaved work may be lost)","إنهاء إجباري بعد 5 ثوانٍ للتطبيقات غير المستجيبة أو العاملة في الخلفية (قد تفقد العمل غير المحفوظ)")};

                var duration=Field(L("Normal session duration (minutes)","مدة جلسة الحظر العادية بالدقائق"),"25");
                var durationLabel=Body.Children[Body.Children.IndexOf(duration)-1]; Body.Children.Remove(durationLabel); Body.Children.Remove(duration);
                Action(L("Block now","احظر الآن"),async()=>
                {
                    if(!int.TryParse(duration.Text,out var minutes) || minutes is <1 or >1440)
                        throw new InvalidOperationException(L("Choose 1–1440 minutes.","اختر مدة بين دقيقة و1440 دقيقة."));
                    if(catalog.SelectedItems.Count>0 && !await AddSelected())return;
                    var draft=Draft().Validate();
                    if(draft.BlockApps.Count+draft.Domains.Count+draft.Addresses.Count==0)
                        throw new InvalidOperationException(L("Select an app or enter a blocked domain first.","حدّد تطبيقًا أو أدخل نطاقًا لحظره أولًا."));
                    await Send(new("save-start",Policy:draft,Minutes:minutes));
                });
                EmphasizeLast();
                SelectResults();ClearResults(); Body.Children.Add(durationLabel); Body.Children.Add(duration); Body.Children.Add(force);
            }
            else {SelectResults();ClearResults();}
            Action(allowed?L("Save selected as allowed","حفظ المحدد في قائمة السماح"):L("Save selected for later","حفظ المحدد لجلسة لاحقة"),async()=>
            {
                if(await AddSelected())await Send(new("save",Policy:Draft().Validate()));
            });
            Action(L("Scan again","إعادة الفحص"),async()=>{if(!scanning)await ScanApplications();});
            Section(allowed?L("Allowed applications","التطبيقات المسموحة"):L("Saved block rules","قواعد الحظر المحفوظة")); Body.Children.Add(list);
            Label(L("Match new rules by","مطابقة القواعد الجديدة حسب"));Body.Children.Add(match); Browse();
            Button(L("Remove selected rule","إزالة القاعدة المحددة"),()=>{if(list.SelectedItem is AppRule r){apps.Remove(r);list.Items.Refresh();}});

        }
        if(!allowed)
        {
            domains=Field(L("Blocked domains · one per line","النطاقات المحظورة · نطاق في كل سطر"),string.Join("\n",policy.Domains),true);
            addresses=Field(L("Dedicated remote IPs · applies to all owner applications, including permitted ones","عناوين IP المخصصة · تسري على جميع تطبيقات المالك بما فيها المسموحة"),string.Join("\n",policy.Addresses),true);
        }
        if(allowed) lessons=Field(L("Allowed lecture URLs · exact HTTPS links","روابط المحاضرات المسموحة · روابط HTTPS كاملة"),string.Join("\n",policy.Lessons),true);

        Policy Draft()=>policy with{BlockApps=page==2?apps:policy.BlockApps,AllowApps=allowed?apps:policy.AllowApps,
            Domains=domains==null?policy.Domains:Lines(domains),Lessons=lessons==null?policy.Lessons:Lines(lessons),
            Addresses=addresses==null?policy.Addresses:Lines(addresses),Force=force?.IsChecked??policy.Force};
        Action(L("Save list","حفظ القائمة"),async()=>await Send(new("save",null,Draft()))); EmphasizeLast();
        Section(L("Transfer lists","نقل القوائم"));
        Action(L("Export all lists","تصدير جميع القوائم"),async()=>{var p=new Microsoft.Win32.SaveFileDialog{Filter="JSON|*.json"};if(p.ShowDialog(this)==true)await File.WriteAllTextAsync(p.FileName,JsonSerializer.Serialize(Draft().Validate(),Wire.Json));});
        Action(L("Import and replace all lists","استيراد واستبدال جميع القوائم"),async()=>{var p=new Microsoft.Win32.OpenFileDialog{Filter="JSON|*.json"};if(p.ShowDialog(this)==true){var loaded=JsonSerializer.Deserialize<Policy>(await File.ReadAllTextAsync(p.FileName),Wire.Json)??throw new InvalidDataException();await Send(new("save",null,loaded.Validate()));}});
    }
}

















