using System;
using System.ComponentModel;
using System.Threading.Tasks;
using FocusLock.Core;
namespace FocusLock.Desktop;
internal sealed class Workspace : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public View? State { get; private set; }
    public bool Arabic { get; set; }=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ar";
    public string L(string en,string ar)=>Arabic?ar:en;
    private string notice="";
    public string Notice { get=>notice; set { notice=value; Refresh(); } }
    public double MinuteAngle=>(State?.Seconds??0)%3600/10.0;
    public string Timer=>State==null?"—":State.Seconds>=3600?TimeSpan.FromSeconds(State.Seconds).ToString(@"h\:mm\:ss"):TimeSpan.FromSeconds(State.Seconds).ToString(@"mm\:ss");
    public bool Running=>State?.Seconds>0;
    /// <summary>Share of the session already woven, 0..1. Zero when idle or when the service predates session length.</summary>
    public double Progress=>State is {Seconds:>0,Length:>0}?Math.Clamp(1-(double)State.Seconds/State.Length,0,1):0;
    public string EndsAt=>State is {Seconds:>0}?L("Ends at ","تنتهي الساعة ")+DateTime.Now.AddSeconds(State.Seconds).ToString("t"):L("No session running","لا توجد جلسة الآن");
    public string Status=>State==null?L("Service offline","الخدمة غير متصلة"):!State.Enrolled?L("Set your PIN in Settings","عيّن رمز التطبيق من الإعدادات"):State.Seconds>0?(State.Strict?L("Strict session","جلسة صارمة"):L("Focus session","جلسة تركيز")):L("Ready to focus","جاهز للتركيز");
    public string Counts=>State==null?"":L($"{State.Policy.BlockApps.Count} applications    ·    {State.Policy.Domains.Count} websites",$"{State.Policy.BlockApps.Count} تطبيقات    ·    {State.Policy.Domains.Count} مواقع");
    public string Stats=>State==null?"—":L($"Completed    {State.Completed}\nEnded early    {State.Interrupted}",$"جلسات مكتملة    {State.Completed}\nجلسات أُوقفت مبكرًا    {State.Interrupted}");
    public string Diagnostics
    {
        get
        {
            if(State==null) return L("Install and start FocusLockService, then reopen Diagnostics.","ثبّت خدمة FocusLockService وشغّلها ثم افتح التشخيص.");
            string Browser(string name)=>State.Browsers.TryGetValue(name,out var seen) && DateTimeOffset.UtcNow-seen<TimeSpan.FromSeconds(10)?L("connected","متصل"):L("extension offline","الإضافة غير متصلة");
            return State.Network+"\nChrome   "+Browser("chrome")+"\nEdge   "+Browser("edge");
        }
    }
    public void Refresh()=>PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(""));
    public async Task<Reply> Send(Request request)
    {
        var reply=await Client.Send(request);
        if(!reply.Ok) throw new InvalidOperationException(reply.Message);
        State=reply.View; Refresh(); return reply;
    }
    public async Task Poll()
    {
        try { await Send(new("status")); }
        catch { State=null; Refresh(); }
    }
}


