import sys
from PIL import Image, ImageDraw
S=1024; K=4  # supersample
GREEN_T=(19,128,78); GREEN_B=(8,72,44); GOLD=(212,166,74); SAND=(243,239,230); RED=(176,64,44); INK=(10,77,48)
def render(detail=True):
    W=S*K; im=Image.new('RGBA',(W,W),(0,0,0,0))
    # gradient tile
    grad=Image.new('RGBA',(W,W))
    gd=ImageDraw.Draw(grad)
    for y in range(W):
        t=y/W; gd.line([(0,y),(W,y)],fill=tuple(int(a+(b-a)*t) for a,b in zip(GREEN_T,GREEN_B))+(255,))
    mask=Image.new('L',(W,W),0); m=ImageDraw.Draw(mask)
    pad=56*K; m.rounded_rectangle([pad,pad,W-pad,W-pad],radius=220*K,fill=255)
    im.paste(grad,(0,0),mask)
    d=ImageDraw.Draw(im)
    s=lambda v:int(v*K)
    # shackle (gold)
    cx=512; sw=74 if detail else 96; half=168
    d.arc([s(cx-half-sw/2),s(200),s(cx+half+sw/2),s(200+2*half+sw)],180,360,fill=GOLD,width=s(sw))
    top=200+half+sw/2-3
    d.rectangle([s(cx-half-sw/2),s(top),s(cx-half+sw/2),s(500)],fill=GOLD)
    d.rectangle([s(cx+half-sw/2),s(top),s(cx+half+sw/2),s(500)],fill=GOLD)
    # body
    bx0,by0,bx1,by1=250,452,774,850
    body=Image.new('L',(W,W),0); ImageDraw.Draw(body).rounded_rectangle([s(bx0),s(by0),s(bx1),s(by1)],radius=s(70),fill=255)
    layer=Image.new('RGBA',(W,W),(0,0,0,0)); ld=ImageDraw.Draw(layer)
    ld.rectangle([0,0,W,W],fill=SAND)
    if detail:
        # Sadu band: red ground, sand teeth top and bottom, gold diamonds
        y0,y1=690,800; ld.rectangle([0,s(y0),W,s(y1)],fill=RED)
        n=6; w=(bx1-bx0)/n; t=26
        for i in range(n+1):
            l=bx0+i*w-w/2
            for a,b in ((l,l+w/2),(l+w/2,l+w)):
                ld.polygon([(s(a),s(y0)),(s(b),s(y0)),(s((a+b)/2),s(y0+t))],fill=SAND)
                ld.polygon([(s(a),s(y1)),(s(b),s(y1)),(s((a+b)/2),s(y1-t))],fill=SAND)
        for i in range(n):
            c=bx0+i*w+w/2; m_=(y0+y1)/2; r=20
            ld.polygon([(s(c),s(m_-r)),(s(c+r),s(m_)),(s(c),s(m_+r)),(s(c-r),s(m_))],fill=GOLD)
        ky=575; kr=58
    else:
        ky=650; kr=92
    # keyhole: green diamond
    ld.polygon([(s(cx),s(ky-kr)),(s(cx+kr),s(ky)),(s(cx),s(ky+kr)),(s(cx-kr),s(ky))],fill=INK)
    im.paste(layer,(0,0),body)
    return im.resize((S,S),Image.LANCZOS)
big=render(True); small=render(False)
big.save('FocusLock.png')
sizes=[16,24,32,48,64,128,256]
frames=[(small if z<=32 else big).resize((z,z),Image.LANCZOS) for z in sizes]
frames[-1].save('FocusLock.ico',format='ICO',sizes=[(z,z) for z in sizes],append_images=frames[:-1])
sheet=Image.new('RGBA',(700,300),(245,239,227,255)); x=10
for f in frames: sheet.paste(f,(x,10),f); x+=f.width+12
dark=Image.new('RGBA',(700,300),(14,21,18,255)); x=10
for f in frames: dark.paste(f,(x,10),f); x+=f.width+12
c=Image.new('RGBA',(700,600)); c.paste(sheet,(0,0)); c.paste(dark,(0,300)); c.save('sheet.png')
