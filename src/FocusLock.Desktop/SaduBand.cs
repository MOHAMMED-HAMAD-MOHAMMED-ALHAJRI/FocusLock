using System;
using System.Windows;
using System.Windows.Media;

namespace FocusLock.Desktop;

/// <summary>
/// A strip of Sadu weave (the Najdi tent-weaving band: rows of teeth around a diamond) that fills
/// cell by cell as a session runs. Woven cells carry the weave colours; unwoven cells are warp threads only.
/// Mirrors with FlowDirection, so the weave grows from the reading edge in Arabic and English.
/// </summary>
internal sealed class SaduBand : FrameworkElement
{
    public static readonly DependencyProperty ProgressProperty=DependencyProperty.Register(nameof(Progress),typeof(double),typeof(SaduBand),
        new FrameworkPropertyMetadata(0.0,FrameworkPropertyMetadataOptions.AffectsRender,null,(_,v)=>Math.Clamp((double)v,0,1)));
    public double Progress { get=>(double)GetValue(ProgressProperty); set=>SetValue(ProgressProperty,value); }

    private Geometry[] teeth=[],diamonds=[];
    private Geometry? rules;
    private Size built;
    private Brush? penSource;
    private Pen? warp;

    protected override Size MeasureOverride(Size available)=>new(double.IsInfinity(available.Width)?240:available.Width,28);

    private void Build(Size size)
    {
        built=size;
        double h=size.Height,w=h;                       // square cells
        int count=Math.Max(1,(int)Math.Floor(size.Width/w));
        double left0=(size.Width-count*w)/2;
        teeth=new Geometry[count]; diamonds=new Geometry[count];
        double tooth=h*0.26,inset=3;
        for(int i=0;i<count;i++)
        {
            double l=left0+i*w,r=l+w,cx=l+w/2,cy=h/2;
            var t=new StreamGeometry();
            using(var g=t.Open())
            {
                // upper teeth point down, lower teeth point up: the Sadu "ʿuwairjan" edge
                foreach(var (a,b) in new[]{(l,cx),(cx,r)})
                {
                    g.BeginFigure(new Point(a,inset),true,true); g.LineTo(new Point(b,inset),false,false); g.LineTo(new Point((a+b)/2,inset+tooth),false,false);
                    g.BeginFigure(new Point(a,h-inset),true,true); g.LineTo(new Point(b,h-inset),false,false); g.LineTo(new Point((a+b)/2,h-inset-tooth),false,false);
                }
            }
            t.Freeze(); teeth[i]=t;
            double d=h*0.2;
            var dia=new StreamGeometry();
            using(var g=dia.Open())
            {
                g.BeginFigure(new Point(cx,cy-d),true,true);
                g.LineTo(new Point(cx+d,cy),false,false); g.LineTo(new Point(cx,cy+d),false,false); g.LineTo(new Point(cx-d,cy),false,false);
            }
            dia.Freeze(); diamonds[i]=dia;
        }
        var lines=new GeometryGroup();
        lines.Children.Add(new RectangleGeometry(new Rect(left0,0,count*w,1.5)));
        lines.Children.Add(new RectangleGeometry(new Rect(left0,h-1.5,count*w,1.5)));
        lines.Freeze(); rules=lines;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var size=new Size(ActualWidth,ActualHeight);
        if(size.Width<=0 || size.Height<=0) return;
        if(size!=built) Build(size);
        var weft=TryFindResource("SaduRed") as Brush; var gold=TryFindResource("Gold") as Brush;
        var outline=TryFindResource("Outline") as Brush;
        if(weft==null || gold==null || outline==null) return;
        if(!ReferenceEquals(outline,penSource)) { penSource=outline; warp=new Pen(outline,1); warp.Freeze(); }
        int woven=(int)Math.Floor(Progress*teeth.Length);
        dc.DrawGeometry(Progress>0?gold:outline,null,rules);
        for(int i=0;i<teeth.Length;i++)
        {
            if(i<woven) { dc.DrawGeometry(weft,null,teeth[i]); dc.DrawGeometry(gold,null,diamonds[i]); }
            else { dc.DrawGeometry(null,warp,teeth[i]); dc.DrawGeometry(null,warp,diamonds[i]); }
        }
    }
}
