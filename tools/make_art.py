"""The mod's icon and banner (Package), all drawn here: python3 tools/make_art.py, with Pillow, Inter and DejaVu Serif."""
import math

from PIL import Image, ImageDraw, ImageFilter, ImageFont

C={'A':(208,48,48),'B':(222,172,24),'X':(56,100,208),'Y':(56,152,64)}
GOLD=(232,164,52); BG=(35,27,18); INK=(16,12,8); LINE=(120,104,80)
F='/usr/share/fonts/opentype/inter/Inter-SemiBold.otf'
def button(d,x,y,r,n):
    d.ellipse((x-r*1.28,y-r*1.28,x+r*1.28,y+r*1.28),fill=GOLD); d.ellipse((x-r,y-r,x+r,y+r),fill=INK)
    q=r*.88; d.ellipse((x-q,y-q,x+q,y+q),fill=C.get(n,(112,104,128)))
    if n in C: d.text((x,y),n,font=ImageFont.truetype(F,int(r*1.15)),fill='white',anchor='mm')
    else:
        a=r*.5; p={'v':((-a,-a*.8),(a,-a*.8),(0,a)),'^':((-a,a*.8),(a,a*.8),(0,-a)),'<':((a*.8,-a),(a*.8,a),(-a,0)),'>':((-a*.8,-a),(-a*.8,a),(a,0))}[n]
        d.polygon([(x+i,y+j) for i,j in p],fill='white')
def staff(d,x0,x1,y,g,w):
    for i in range(5): d.rectangle((x0,y+i*g-w/2,x1,y+i*g+w/2),fill=LINE)
def egg(cx,cy,a,b,taper,n=240):    # a sweet potato: thick at the left end, thin at the right
    t=[2*math.pi*i/n for i in range(n)]
    return [(cx+a*math.cos(i),cy+b*math.sin(i)*(1-taper*math.cos(i))) for i in t]

def ocarina(s):
    """An ocarina on its own, s wide and high, lying flat with its mouthpiece up."""
    im=Image.new('RGBA',(s,s)); d=ImageDraw.Draw(im); u=s/100
    edge,dark,blue,light=(18,28,62),(38,78,158),(66,122,210),(134,184,244)
    def poly(p,c): d.polygon([(x*u,y*u) for x,y in p],fill=c)
    # the mouthpiece, with its gold ring and its window
    poly([(29,14),(45,14),(51,45),(25,45)],edge); poly([(31.5,16.5),(42.5,16.5),(48,45),(28,45)],blue)
    poly([(31.5,16.5),(35,16.5),(33,45),(28,45)],light)
    poly([(26,29),(48,29),(50,37),(24.5,37)],edge); poly([(28.6,31),(45.8,31),(47,35),(27.6,35)],GOLD)
    # the body: its edge, its shade, its color, its shine
    poly(egg(50,58,46,24,.36),edge); poly(egg(50,58,43,21.2,.36),dark); poly(egg(49.2,56,40.5,18,.38),blue)
    shine=Image.new('RGBA',(s,s),light+(0,)); q=ImageDraw.Draw(shine)
    q.polygon([(x*u,y*u) for x,y in egg(38,46,20,4.6,.3)],fill=light+(255,)); im.alpha_composite(shine.filter(ImageFilter.GaussianBlur(1.1*u)))
    d=ImageDraw.Draw(im)
    # the holes for the fingers
    for x,y,r in ((26,60,5.2),(41,56.5,4.6),(41,69,3.9),(55,55.5,4.1),(55,66.5,3.5),(68,56,3.4),(79,57.5,2.6)):
        d.ellipse(((x-r-1)*u,(y-r-.4)*u,(x+r+1)*u,(y+r+1.6)*u),fill=light); d.ellipse(((x-r)*u,(y-r)*u,(x+r)*u,(y+r)*u),fill=edge)
    return im

def note(d,x,y,h,two=False,c=GOLD):    # its (first) head at x, y; h: how high its stem is
    w=h*.26; r=h*.075
    heads=[(x,y)]+([(x+h*.62,y-h*.12)] if two else [])
    for a,b in heads:
        p=[(w*math.cos(t/20*math.pi),w*.72*math.sin(t/20*math.pi)) for t in range(40)]; k=-.35
        d.polygon([(a+i*math.cos(k)-j*math.sin(k),b+i*math.sin(k)+j*math.cos(k)) for i,j in p],fill=c)
        d.rectangle((a+w*.72,b-h,a+w*.72+r*2,b-h*.05),fill=c)
    top=[(a+w*.72,b-h) for a,b in heads]
    if two: d.polygon([top[0],(top[1][0]+r*2,top[1][1]),(top[1][0]+r*2,top[1][1]+h*.24),(top[0][0],top[0][1]+h*.24)],fill=c)
    else:
        a,b=top[0]; d.polygon([(a,b),(a+h*.12,b+h*.18),(a+h*.42,b+h*.36),(a+h*.36,b+h*.66),(a+h*.32,b+h*.45),(a+r,b+h*.3)],fill=c)

S=256*4; im=Image.new('RGBA',(S,S)); d=ImageDraw.Draw(im)
d.rounded_rectangle((0,0,S-1,S-1),S*.17,fill=GOLD); d.rounded_rectangle((S*.035,S*.035,S*.965,S*.965),S*.14,fill=BG)
o=ocarina(int(S*.86)).rotate(14,Image.BICUBIC); im.alpha_composite(o,(int(S*.06),int(S*.13)))
note(d,S*.64,S*.33,S*.21,True); note(d,S*.13,S*.30,S*.16,c=(250,206,120))
im.resize((256,256),Image.LANCZOS).save('Package/icon.png')
W,H=1400*2,400*2; im=Image.new('RGB',(W,H),BG); d=ImageDraw.Draw(im)
f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',190)
d.text((W/2,150),'Songs of Hyrule',font=f,fill=GOLD,anchor='mm')
staff(d,0,W,325,84,6)
step=42; notes=[('^',3),('^',3),('v',0),('v',0),('<',1),('>',2)]    # the secret song
for i,(n,s) in enumerate(notes): button(d,W*(.14+i*.144),325+4*84+step-s*step,58,n)
im.resize((1400,400),Image.LANCZOS).save('Package/banner.png',optimize=False)
