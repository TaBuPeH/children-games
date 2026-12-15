"""Generate original, low-resolution scenery and animated animal fighters with Pillow."""
from PIL import Image, ImageDraw, ImageOps, ImageFilter
import numpy as np
from math import sin, cos, pi
import random as rng
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / 'art'
OUT.mkdir(exist_ok=True)
ink = '211832'


def save_art(image, name, **options):
    # Avoid truncating an asset still mapped by the compiler or a viewer.
    dest=OUT/name
    temp=OUT/('.'+name+'.tmp')
    try:
        image.save(temp,format=Image.registered_extensions()[dest.suffix],**options)
        if not dest.exists() or dest.read_bytes()!=temp.read_bytes():
            temp.replace(dest)
    finally:
        temp.unlink(missing_ok=True)


def canvas(size, color=None, scale=1):
    global im, d, S
    S=scale
    im = Image.new("RGBA", (size[0]*S,size[1]*S), color)
    d = ImageDraw.Draw(im)


def rect(x,y,w,h,c):
    d.rectangle((x*S,y*S,(x+w)*S-1,(y+h)*S-1),'#'+c)


def oval(x,y,w,h,c):
    d.ellipse(((x-w)*S,(y-h)*S,(x+w)*S,(y+h)*S),'#'+c)


def poly(c,*points):
    d.polygon([(x*S,y*S) for x,y in zip(points[::2],points[1::2])],fill='#'+c)


def line(c,n,*points):
    d.line([(x*S,y*S) for x,y in zip(points[::2],points[1::2])],fill='#'+c,width=n*S,joint="curve")


def mix(a,b,t):
    return ''.join('%02x'%round(int(a[i:i+2],16)*(1-t)+int(b[i:i+2],16)*t) for i in (0,2,4))


def pagoda(x,y,s,c,light):
    for j in range(4):
        yy=y-j*s*1.6
        w=s*(2.2-j*.27)
        rect(x-w*.56,yy-s*1.6,w*1.12,s*1.8,c)
        for k in (-1,0,1):
            rect(x+w*k*.34-s*.09,yy-s*1.18,s*.22,s*.65,light)
        poly(c,x-w,yy-s*2.25,x-w*.92,yy-s*1.86,x-w*.55,yy-s*1.97,
             x,yy-s*2.75,x+w*.55,yy-s*1.97,x+w*.92,yy-s*1.86,x+w,yy-s*2.25,
             x+w*.88,yy-s*1.53,x+w*.32,yy-s*1.35,x-w*.32,yy-s*1.35,x-w*.88,yy-s*1.53)
        line(c,1,x-w,yy-s*2.36,x-w*.88,yy-s*1.8)
        line(c,1,x+w,yy-s*2.36,x+w*.88,yy-s*1.8)
    line(c,2,x,y-9.2*s,x,y-6*s)
    for k in range(4):
        oval(x,y-(7.55+k*.32)*s,s*(.26-.04*k),1,c)


def blossoms(x,y,w,h):
    for k in range(40):
        a,b=rng.uniform(-1,1),rng.uniform(-1,1)
        if a*a+b*b>1: continue
        u,v=int(x+w*a),int(y+h*b)
        c=rng.choice(['662341','832848','a63452','c94060','f57078','ff9c8b'])
        oval(u,v,rng.randint(2,7),rng.randint(2,4),c)
        for j in range(9):
            rect(u+rng.randint(-8,8),v+rng.randint(-6,6),rng.randint(1,4),rng.randint(1,3),c)


def weather_arenas():
    # Sky, horizon, three ridges, lake, decking, shadow and reflected light.
    palettes={
        'bamboo':'1a9ed6 a5ffe1 72d6a0 33a477 136653 38c3a1 c59e57 103932 fffca7',
        'rain':'18355a 76e4e6 54aab7 28758e 17436b 21829c 477da2 101e40 79edff',
        'storm':'1c103c ff88ba a354ac 603581 321f65 7f4dab 75518c 140f38 ffaded',
        'snow':'4871d9 ffe4f8 9eace3 6984c7 3e5793 82c4ef bcdafa 273362 fff7ce'
    }
    for seed,(name,colors) in enumerate(palettes.items()):
        rng.seed(830+seed)
        sky,horizon,far,mid,near,water,wood,dark,glow=colors.split()
        snow=name=='snow'
        grove=name=='bamboo'
        wet=name in ('rain','storm')
        canvas((640,360),scale=2)
        for y in range(209):
            rect(0,y,640,1,mix(sky,horizon,min(1,y/152)))
        if not wet:
            oval(404,99,31,31,glow)
            oval(404,99,27,27,'fffdf3')
        for j in range(44):
            x,y=rng.randint(0,640),rng.randint(0,134)
            base=mix(sky,horizon,y/152)
            c=mix(base,dark if wet else 'ffffff',.47 if wet else .32)
            for k in range(7):
                oval(x+rng.randint(-48,48),y,26,rng.randint(4,21 if wet else 6),c)
            rect(x-59,y+4,108,1,mix(base,horizon,.4))
        for j,c in enumerate((far,mid,near)):
            for x in range(-65,730,76):
                y=rng.randint(80,134)+25*j-int(abs(320-x)*.07)
                w=rng.randint(69,116)
                poly(c,x-w,y+92,x-24,y+18,x,y,x+29,y+26,x+w,y+77,x+w,215,x-w,215)
                poly(mix(c,horizon,.22),x,y,x+29,y+26,x+w,y+77,x+32,y+45,x+17,y+40)
                if snow:
                    poly('edffff' if not j else 'c8e3ff',x-40,y+35,x-24,y+18,x,y,x+29,y+26,
                         x+50,y+41,x+22,y+29,x+13,y+32,x+4,y+19,x-14,y+32,x-12,y+23)
            if j==1:
                pagoda(484 if name!='rain' else 158,159,9,near,'ffbc66')
        # A mountain lake reflects the skyline in rippled strips.
        reflection=ImageOps.flip(im.crop((0,122*S,640*S,182*S)))
        reflection=Image.blend(reflection,Image.new('RGBA',reflection.size,'#'+water),.6)
        im.paste(reflection,(0,182*S))
        for j in range(240):
            x,y=rng.randint(0,640),rng.randint(182,230)
            rect(x,y,rng.randint(2,29),1,mix(water,glow if j%3 else dark,rng.random()*.6))
        if grove:
            for x,w in [(197,19),(220,8),(451,12)]:
                for j in range(w):
                    h=rng.randint(113,131)
                    rect(x+j,h,1,190-h,rng.choice(['abffed','8ae3de','84ddcc']))
                for j in range(22):
                    oval(x+rng.randint(-8,w+7),rng.randint(182,190),7,3,'bffff0')
        else:
            # A vermilion shrine gate standing in the shallows.
            x=430 if name=='rain' else 194
            for u in (x-34,x+34):
                rect(u-5,122,10,75,dark)
                rect(u-4,122,5,62,'bc384c')
                rect(u-4,122,1,62,'ff9066')
                rect(u-7,185,14,12,dark)
                rect(u-12,198,24,1,glow)
            rect(x-51,140,102,6,'a32f48')
            rect(x-51,140,102,1,'ff9162')
            rect(x-5,121,10,20,dark)
            for i in range(-62,63):
                y=int(119-8*(i/62)**4)
                rect(x+i,y,1,7,dark)
                if abs(i)<55: rect(x+i,y+7,1,5,'cf4650')
                if snow: rect(x+i,y-4,1,5,'f4fdff')
        for side in (-1,1):
            edge=0 if side==1 else 640
            if grove:
                for j in range(14):
                    x=edge+side*rng.randint(0,113)
                    lean=side*rng.randint(-52,62)
                    w=5+j//2
                    line(dark,w+3,x,239,x+lean,-2)
                    line('22654a',w,x,239,x+lean,-2)
                    line('8ed653',2,x+side*2,239,x+lean+side*2,-2)
                    for y in range(12+j*4,231,53):
                        u=x+lean*(239-y)/241
                        rect(u-w//2-1,y,w+2,3,dark)
                        rect(u-w//2,y+2,w,1,'b5e94f')
                        if rng.random()<.54:
                            for k in range(6):
                                dx=side*rng.randint(-20,54)
                                dy=rng.randint(-27,18)
                                poly(rng.choice(['398a39','78c841','c5ed5c']),u,y,u+dx*.6,y+dy*.5-5,u+dx,y+dy,u+dx*.6,y+dy*.5+3)
            else:
                for j in range(15):
                    x=edge+side*rng.randint(0,130-j*6)
                    h=rng.randint(58,94)+j*8
                    rect(x-4,214-h,9,h+15,dark)
                    for k in range(7):
                        y=216-h+k*h//9
                        w=int((.09+k*.025)*h)
                        poly(dark,x,y,x-w,y+43,x-4,y+37,x+w,y+44)
                        poly('eefbff' if snow else near,x,y,x-w,y+38,x-4,y+27,x+w,y+38)
        # Low stone wall, brass lamps and wet or snow-lined planks.
        for x in range(0,641,40):
            rect(x-3,211,6,20,dark)
        rect(0,208,640,5,dark)
        rect(0,207,640,2,'ffffff' if snow else wood)
        for x in (51,589):
            rect(x-5,173,10,62,dark)
            rect(x-14,154,28,30,dark)
            rect(x-10,157,20,22,'ff8a30')
            rect(x-7,158,14,17,'fff198')
            rect(x-1,154,2,28,dark)
            poly(dark,x-22,155,x,137,x+22,155)
            if snow: poly('f3ffff',x-23,152,x,135,x+23,152,x,144)
        for j,(top,bottom) in enumerate(zip([231,238,247,259,275,296],[238,247,259,275,296,360])):
            rect(0,top,640,bottom-top,dark)
            base=mix(wood,dark,j*.12)
            rect(0,top,640,bottom-top-2,base)
            rect(0,top,640,1,mix(wood,glow,.5))
            for k in range(85):
                x,y=rng.randint(0,640),rng.randint(top+1,bottom-3)
                rect(x,y,rng.randint(4,35),1,mix(base,glow if k%2 else dark,.18))
            for k in range(-4,5):
                x=320+(k+j%2*.5)*(102+17*j)
                line(dark,2,x,top,x+(x-320)*.06,bottom-1)
        if snow:
            for j in range(130):
                x=rng.randint(0,640)
                oval(x,232+rng.randint(0,4),rng.randint(6,23),rng.randint(2,7),'ecffff')
                if abs(x-320)>205: oval(x,rng.randint(235,302),14,3,'dbf9ff')
        scene=np.asarray(im.convert('RGB'),dtype=np.float32)
        y,x=np.mgrid[:720,:1280].astype(np.float32)/2
        scene*= (1-.24*((x-320)/320)**2-.22*(y/360)**3)[...,None]
        for u in (51,589):
            scene+=np.exp(-((x-u)**2+(y-167)**2)/1100)[...,None]*[120,65,21]
            if wet:
                scene+=np.exp(-((x-u)**2/420+(y-238)**2/2600))[...,None]*[139,65,29]
        scene+=np.random.default_rng(seed).normal(0,1.7,x.shape)[...,None]
        save_art(Image.fromarray(np.uint8(np.clip(scene,0,255))),name+'.png')


def landscape():
    global d, im
    rng.seed(206)
    canvas((640,360),scale=2)
    stops=[(0,'473063'),(40,'a64768'),(86,'ff775a'),(130,'ffb567'),(184,'ffea9e'),(250,'ff9160')]
    for (a,c),(b,z) in zip(stops,stops[1:]):
        for y in range(a,b): rect(0,y,640,1,mix(c,z,(y-a)/(b-a)))
    for r in range(115,43,-1):
        for y in range(-r,r+1):
            h=int((r*r-y*y)**.5)
            if h<1: continue
            if r%4==0:
                u,v,w,_=im.getpixel(((320+h)*S,(135+y)*S))
                color=mix('%02x%02x%02x'%(u,v,w),'ffdf88',.075)
                rect(320-h,135+y,2*h,1,color)
    oval(320,135,47,47,'ffdd84')
    oval(320,135,43,43,'fff5bc')
    for j in range(54):
        x,y=rng.randint(0,640),rng.randint(18,166)
        if abs(x-320)<65 and y<128: continue
        cloud=mix('e56b79','ffdb8a',y/166)
        w=rng.randint(12,65)
        line(cloud,2,x-w,y,x+w,y)
        for k in range(8):
            oval(x+rng.randint(-w,w),y-2,rng.randint(6,23),rng.randint(1,6),cloud)
        rect(x-w+13,y+2,w,1,'ffce85')
    for idx,(dark,pale) in enumerate([('bc6061','ed8c69'),('854563','b75a65'),('553458','82435c')]):
        x=-30
        while x<705:
            w=rng.randint(28,78)
            y=round(137+idx*24-abs(x-320)*.18+rng.randint(-17,21))
            if abs(x-320)<60: y+=25
            ridge=[(x-w,y+81),(x-w*.74,y+40),(x-w*.45,y+31),(x-w*.2,y+7),(x,y),
                   (x+w*.15,y+12),(x+w*.27,y+14),(x+w*.6,y+49),(x+w,y+63)]
            d.polygon([(a*S,b*S) for a,b in ridge+[(x+w,240),(x-w,240)]],'#'+dark)
            d.polygon([(a*S,b*S) for a,b in ridge[4:]+[(x+w*.5,y+47),(x+w*.3,y+40),(x+w*.1,y+17),
                                (x+w*.15,y+34),(x-w*.18,y+12)]],'#'+pale)
            x+=rng.randint(32,85)
        if idx==0:
            for j in range(27):
                rect(rng.randint(0,600),rng.randint(150,185),rng.randint(6,126),rng.randint(1,3),'ffb975')
            pagoda(183,167,6,'804061','ffbd77')
        if idx==1: pagoda(474,180,11,'543055','ffbc68')
    for x in range(640):
        y=int(172+32*sin(x/135-1)+7*sin(x/31)+rng.random()*5)
        rect(x,y,1,234-y,'39244b')
        if rng.random()<.25:
            h=rng.randint(4,23)
            poly('39244b',x-4,y,x,y-h,x+4,y)
    # Timber balustrade and sunlit deck
    rect(0,207,640,4,'261c39')
    rect(0,208,640,1,'be5250')
    rect(0,225,640,6,'321d37')
    rect(0,224,640,2,'a84244')
    for x in range(0,642,16):
        rect(x-2,209,5,16,'392039')
        rect(x-1,211,2,12,'9a4443')
    for x in range(0,642,64):
        rect(x-5,200,11,34,'271832')
        rect(x-3,202,5,28,'93363d')
        rect(x-7,199,15,4,'341f38')
        rect(x-6,198,13,2,'ec8d55')
        oval(x,196,3,2,'683143')
    for j,(a,b) in enumerate(zip([231,237,245,256,271,291,317],[237,245,256,271,291,317,360])):
        rect(0,a,640,b-a,'372038')
        rect(0,a,640,b-a-2,mix('e68353','59253b',j/6))
        rect(0,a,640,1,mix('ffbc6e','aa4847',j/6))
        for k in range(63):
            x,y=rng.randint(-20,638),rng.randint(a+1,b-3)
            rect(x,y,rng.randint(2,35),1,mix('e18252','65233a',min(1,max(0,j/6+rng.uniform(-.35,.35)))))
        for k in range(-6,7):
            x=320+(k+(j%2)*.5)*(94+j*21)
            line('49203a',2,x,a,x+(x-320)*(b-a)*.004,b-1)
            rect(x+7,a+2,2,1,'432038')
    for side in (0,1):
        # The branches frame the two ends of the bridge.
        poly('281934',-8,231,3,114,30,51,105,-4,-1,-1,0,7,85,0,40,90,25,141,42,231)
        line('361b35',12,-4,120,54,76,108,68,176,15)
        line('361b35',7,79,73,125,81,151,73)
        line('361b35',6,35,102,65,112,107,96)
        for j in range(78):
            x=rng.randint(-12,236 if not side else 208)
            y=rng.randint(-15,124)-x*.45
            blossoms(x,y,22,10)
        for j in range(16):
            blossoms(rng.randint(0,48),rng.randint(182,238),17,11)
        # Hanging paper lantern
        for x,y,s in [(67,127,12),(119,99,8)]:
            line(ink,2,x,55,x,y+26)
            rect(x-2,y+22,5,11,'c0363e')
            rect(x-1,y+19,3,4,'ffbd53')
            oval(x,y,s+2,s+6,ink)
            oval(x,y,s,s+4,'bd2840')
            oval(x+1,y,s-2,s+3,'fa5338')
            oval(x+2,y,s-5,s+2,'ffae48')
            for k in (-1,-.5,0,.5,1):
                line('db3e30',1,x-s+1,y+s*k,x+s-1,y+s*k)
            for k in (-1,1):
                rect(x-6,y+k*(s+3)-2,13,5,ink)
                rect(x-5,y+k*(s+3),11,1,'d48745')
        im=ImageOps.mirror(im)
        d=ImageDraw.Draw(im)
    for j in range(100):
        x,y=rng.randrange(640),rng.randrange(233,306)
        if abs(x-320)<244 and rng.random()<.73: continue
        rect(x,y,3,1,'952742')
        rect(x+1,y-1,rng.randint(2,4),1,rng.choice(['ff8284','ffb39e','ed626c']))
    # Warm shafts of evening light and cool shadows at the edge of the deck.
    scene=np.array(im.convert('RGB'),dtype=np.float32)
    y,x=np.mgrid[:720,:1280].astype(np.float32)/2
    radius=np.hypot(x-320,y-135)
    shade=1-.33*((x-320)/320)**2-.18*(y/360)**3
    scene*=shade[...,None]
    for u,v,w in [(67,127,27),(119,99,19),(573,127,27),(521,99,19),(320,135,86)]:
        scene+=np.exp(-((x-u)**2+(y-v)**2)/(w*w))[...,None]*[64,36,19]
    reflection=np.exp(-((x-320)**2/175**2+(y-232)**2/42**2))
    scene+=reflection[...,None]*[46,24,12]
    scene+=np.random.default_rng(515).normal(0,1.9,x.shape)[...,None]
    save_art(Image.fromarray(np.uint8(np.clip(scene,0,255))),'terrace.png')
    # Later duels move from the sunset terrace through twilight to moonlight.
    lum=scene @ np.array([.30,.58,.12],dtype=np.float32)
    for name,palette in [
            ('dusk',[(13,12,41),(55,37,96),(150,73,137),(247,135,133),(255,237,174)]),
            ('moon',[(7,13,31),(26,39,76),(54,87,135),(84,157,191),(182,236,255)])]:
        colors=np.stack([np.interp(lum,[0,68,124,186,255],channel) for channel in zip(*palette)],axis=2)
        moon=np.clip(45-radius,0,1)*np.clip((lum-201)/26,0,1)
        colors+=moon[...,None]*[47,23,11]
        for u,v in [(67,127),(119,99),(573,127),(521,99)]:
            k=np.exp(-((x-u)**2+(y-v)**2)/376)[...,None]
            colors=colors*(1-k)+scene*k+k*[95,34,8]
        if name=='moon':
            for j in range(90):
                a,b=rng.randrange(380,900),rng.randrange(8,215)
                if lum[b,a]>105 and lum[b,a]<190: colors[b:b+2,a:a+2,:]=[172,222,247]
        save_art(Image.fromarray(np.uint8(np.clip(colors,0,255))),(name+'.png'))




# Fur shadow / base / light, jacket shadow / base / light, sash.
palettes = [
    ('993132','e55225','ff9137','085166','04969b','61e6cd','ffc232'),
    ('a57589','eac5b9','ffede0','7b2147','ce3350','ff7560','ffbe44'),
    ('30253e','ede6e4','ffffff','464c99','597eee','87dbff','ff7042'),
    ('8e442e','e4a247','ffda63','812f63','bc428f','fc8bc3','86fbd7'),
    ('713a44','9c6154','de9160','21654d','4ba34d','ade450','ffb833'),
    ('ae4828','ff8625','ffce51','34224e','694198','b077e5','ff4460'),
    ('5b4875','fff1db','fffdf6','17417e','3175ac','8eddff','ff682c'),
    ('125559','19a271','a1e754','3a1c51','8134a2','da74fc','ffe14e'),
    ('622938','a64c34','e98949','731e41','bf3637','ff9558','ffbd36'),
    ('36405d','7f97b6','c8edff','31325a','4a5193','898cfa','51edee'),
    ('168351','71c836','d3fa42','016965','14a09e','74e0bd','fb625e'),
    ('5a3047','965169','dc7f83','693d2d','b06136','ffb36b','ff9247'),
    ('382233','6d3543','af5146','842138','d7373a','ff9962','facd38'),
    ('186358','62b85e','b1de74','1b4862','168b82','93dfb4','ffc85e'),
    ('a44428','e98440','ffc77c','622663','a33162','fc7085','50f0d0'),
    ('913531','ffae2e','ffe982','6d222c','bc3635','ff9663','ffdf46'),
]
cream='fff2d6'
white='ffffef'


def head(x,y,kind,attacking=False):
    global im,d
    dark,fur,sun,_,_,_,sash=palettes[kind]
    if kind==15:
        for i in range(16):
            u,v=cos(i*pi/8),sin(i*pi/8)
            oval(x+int(25*u),y+int(22*v),15,15,ink)
        for i in range(16):
            u,v=cos(i*pi/8),sin(i*pi/8)
            oval(x+int(25*u),y+int(22*v),13,13,dark)
            oval(x+int(25*u),y+int(22*v),9,9,'d45121')
    if kind==9:
        for j in range(3):
            poly(ink,x-6,y-19+j*8,x-37,y-22+j*11,x-26,y-6+j*11,x-30,y-3+j*11,x-8,y+13)
            poly(fur,x-9,y-14+j*8,x-33,y-18+j*11,x-21,y-3+j*11,x-10,y+9)
    for side in (-1,1):
        a,b=x+side*15,y-13
        if kind in (6,7,10,13): continue
        if kind==12:
            poly(ink,a,b,a+side*16,b-4,a+side*24,b-19,a+side*24,b-1,a+side*17,b+9,a,b+12)
            poly(cream,a,b+1,a+side*17,b-2,a+side*22,b-12,a+side*21,b,a+side*15,b+6,a,b+9)
            continue
        if kind==4:
            oval(a+side*6,b+10,9,17,ink)
            oval(a+side*6,b+10,7,15,dark)
            oval(a+side*7,b+4,5,7,sun)
        elif kind in (1,14):
            line(ink,15,a,b,a+side*7-4,b-20)
            line(fur,11,a,b,a+side*7-4,b-18)
            line('f58583',5,a,b,a+side*7-4,b-17)
        elif kind in (0,3,9,11):
            poly(ink,a-10,b+4,a+side*9,b-15,a+10,b+7)
            poly(sun,a-7,b+2,a+side*8,b-11,a+7,b+4)
            poly(dark,a-4,b+1,a+side*7,b-7,a+5,b+3)
        else:
            oval(a,b+(kind==4)*9,10,10,ink)
            oval(a,b+(kind==4)*9,8,8,dark if kind==2 else sun)
            oval(a,b+(kind==4)*9,5,5,dark)
    if kind==7:
        oval(x-5,y+5,30,27,ink)
        oval(x-5,y+5,28,25,dark)
        oval(x-5,y+5,25,24,sash)
        oval(x-5,y+5,23,23,dark)
    if kind==6:
        poly(ink,x-27,y-7,x-32,y-17,x-5,y-15,x+2,y-22,x-6,y+14,x-30,y+14,x-21,y+3,x-35,y+4)
        poly(cream,x-20,y-5,x-28,y-14,x-1,y-12,x-8,y+12,x-26,y+12,x-18,y+1,x-30,y+2)
    oval(x,y,24,21,ink)
    poly(ink,x-20,y-5,x-28,y+3,x-24,y+4,x-26,y+10,x-14,y+16,x+11,y+17,
         x+26,y+11,x+24,y+7,x+27,y+4,x+21,y-6)
    oval(x,y-1,22,19,fur)
    oval(x+3,y-5,18,14,sun)
    oval(x+1,y-3,20,13,fur)
    poly(dark,x-19,y-6,x-24,y+2,x-20,y+3,x-23,y+9,x-10,y+15,x+7,y+16,x-11,y+1)
    if kind==4:
        oval(x-2,y+2,12,12,'f1a86b')
        oval(x+12,y+2,10,12,'f1a86b')
    if kind in (0,2,3):
        for a in (x-2,x+16):
            oval(a,y+2,8 if a<x else 6,10,ink if kind==2 else dark)
            line(cream,4,a-4,y-8,a+1,y-10)
    if kind in (5,3):
        for a in (-8,2,11):
            poly(ink,x+a-3,y-18,x+a+2,y-18,x+a,y-9)
        for j in (0,6):
            poly(ink,x-21,y-7+j,x-10,y-2+j,x-21,y-2+j)
    # Large swept cheek markings, eyebrows and muzzle.
    poly(cream,x-18,y-5,x-11,y+1,x-5,y+8,x+6,y+9,x+5,y+18,
         x-9,y+16,x-21,y+9,x-15,y+9,x-22,y+3,x-16,y+4)
    poly(cream,x+21,y-3,x+24,y+4,x+21,y+5,x+23,y+10,x+12,y+15,x+10,y+8)
    for a,sign in [(x-1,1),(x+16,-1)]:
        oval(a,y+2,4 if sign==1 else 3,6,ink)
        iris={0:'d98427',3:'83bf62',7:'ecc237',9:'8ebedf',6:'f3af38'}.get(kind,'ae6233')
        oval(a+.6,y+2,2.4,3.8,iris)
        oval(a+1,y+1,1.6,3,ink)
        oval(a+.1,y-.6,1,1,white)
        line(ink,2,a-sign*5,y-5,a+sign*3,y-2)
    oval(x+8,y+12,11,6,cream)
    oval(x+9,y+9,4,2,ink)
    line(ink,1,x+6,y+14,x+9,y+13,x+11,y+14,x+13,y+13)
    if kind==6:
        poly(ink,x-1,y+9,x+9,y+5,x+23,y+8,x+26,y+18,x+20,y+15,x+10,y+19)
        poly('ffad23',x+2,y+9,x+9,y+7,x+22,y+9,x+23,y+14,x+20,y+12,x+11,y+17)
        line('fff15b',2,x+7,y+9,x+18,y+9)
    if kind==7:
        oval(x+7,y+11,16,7,sun)
        rect(x+10,y+8,2,2,ink)
        rect(x+16,y+8,2,2,ink)
        line(ink,1,x+1,y+12,x+7,y+14,x+22,y+13)
        if attacking:
            oval(x+13,y+15,10,4,ink)
            for a in (7,19):
                poly(cream,x+a-1.5,y+12,x+a+1.5,y+12,x+a,y+17)
        else:
            line('d02c59',1,x+16,y+14,x+25,y+17,x+29,y+14)
            line('d02c59',1,x+25,y+17,x+28,y+20)
        for u in (-6,2,10): poly(dark,x+u-3,y-14,x+u+3,y-14,x+u,y-9)
    if kind in (0,4,8,9,14):
        # Long canine muzzle and a wet nose.
        reach={0:21,4:24,8:15,9:29,14:21}[kind]
        oval(x+reach-9,y+12,14,8,ink)
        oval(x+reach-9,y+11,13,7,'f5bb7d' if kind in (4,8) else cream)
        oval(x+reach,y+8,6,4,ink)
        rect(x+reach-2,y+6,3,1,white)
        if kind==4:
            for a in (-1,):
                oval(x+a*23,y-3,10,18,ink)
                oval(x+a*23,y-4,8,16,'5b2a34')
                oval(x+a*24,y-9,6,10,dark)
            oval(x+11,y+16,6,5,ink)
            oval(x+11,y+19,4,5,'ed677b')
            line('9a3351',1,x+11,y+18,x+11,y+23)
    if kind==3:
        for i in (0,5):
            line(ink,1,x-5,y+9+i,x-31,y+5+i*2)
            line(ink,1,x+17,y+9+i,x+29,y+7+i*2)
        oval(x+8,y+9,3,2,'f56677')
    if kind==8:
        oval(x+8,y+13,11,6,'e2a565')
        oval(x+13,y+9,6,4,ink)
        rect(x+12,y+7,3,1,cream)
    if kind==10:
        for a in (-12,14):
            oval(x+a,y-12,12,13,ink)
            oval(x+a,y-12,10,11,fur)
            oval(x+a,y-12,8,8,white)
            oval(x+a+2,y-11,4,5,ink)
            rect(x+a+3,y-14,2,2,cream)
        oval(x+2,y+5,22,12,fur)
        oval(x+2,y+11,18,7,sun)
        line(ink,2,x-13,y+6,x-7,y+10,x+12,y+10,x+19,y+6)
    if kind in (11,12):
        oval(x+9,y+13,17,10,ink)
        oval(x+9,y+13,15,8,'ef8680')
        for a in (-1,1):
            oval(x+9+a*6,y+12,2,3,dark)
            if kind==11: poly(cream,x+9+a*11,y+16,x+9+a*18,y+14,x+9+a*21,y+2)
        if kind==12:
            oval(x+10,y+21,5,4,'ffda57')
            oval(x+10,y+20,3,3,ink)
    if kind==13:
        oval(x+9,y+10,15,8,sun)
        line(dark,2,x+2,y+12,x+13,y+14,x+20,y+11)
        line(ink,5,x-23,y-9,x+5,y-10,x+21,y-8)
        line(sash,3,x-22,y-9,x+5,y-10,x+21,y-8)
    if kind in (0,4,8,9,14):
        line(ink,1,x+reach-2,y+11,x+reach-6,y+14,x+reach-13,y+14,x+reach-16,y+12)
    if kind in (0,3,5,8,9,15) and attacking:
        # Only the cobra has pointed teeth. Keep the others inside the lip line.
        cx=x+{0:14,3:9,5:9,8:10,9:18,15:9}[kind]
        span=7 if kind in (5,8,9,15) else 5
        oval(cx,y+14,span,3,ink)
        oval(cx,y+15,span-3,1,'b14c5f')
        line(cream,2,cx-span+2,y+13,cx,y+12.6,cx+span-2,y+13)
    if kind==1:
        rect(x+7,y+14,2,3,white)
        rect(x+9.5,y+14,2,3,white)
    if kind in (0,1,5):
        line(ink,6,x-21,y-11,x+6,y-14,x+20,y-12)
        line(sash,4,x-21,y-11,x+6,y-14,x+20,y-12)
        line(cream,1,x-15,y-13,x+6,y-15,x+18,y-14)
        oval(x+7,y-14,4,4,ink)
        oval(x+7,y-14,3,3,'ffcf3d')
        rect(x+7,y-15,2,2,cream)


def limb(a,b,c,leg,far,pal):
    dark,fur,sun,shade,cloth,light,sash=pal
    main=shade if far else cloth
    trim=cloth if far else light
    # Draw a tapered sleeve or trouser leg ending in padded wraps.
    for p,q,w,color in [(a,b,21 if leg else 17,ink),(b,c,16 if leg else 13,ink),
                        (b,c,12 if leg else 9,dark),(a,b,17 if leg else 13,main)]:
        line(color,w,*p,*q)
        for x,y in (p,q): oval(x,y,w//2,w//2,color)
    line(trim,3,a[0],a[1]-5,b[0],b[1]-5)
    line(shade,3,a[0],a[1]+4,b[0],b[1]+4)
    u,v=c
    for t,col in [(.55,ink),(.68,'d88a67'),(.80,cream)]:
        x=round(b[0]+(u-b[0])*t)
        y=round(b[1]+(v-b[1])*t)
        oval(x,y,7 if leg else 6,6,col)
    if leg:
        oval(u+2,v,11,6,ink)
        oval(u+2,v-1,9,4,dark if far else ink)
        rect(u-5,v+2,14,2,sash)
        rect(u+4,v-4,5,1,cream)
    else:
        oval(u,v,9,9,ink)
        oval(u,v-1,7,6,dark if far else fur)
        line(sun,2,u-4,v-5,u+2,v-6,u+6,v-3)
        oval(u-4,v+2,4,3,dark)
        rect(u-5,v,4,2,sun)


# Each pose is rooted at the point between the feet. Coordinates in the
# animation sheet leave space for the ears, flowing cloth and extended kicks.
def wings(x,y,pose,bob):
    flap=[0,-5,-9,-5,4,-3,-12,-6,9,-14,-13,-10,0,-12,9,16,-14,-4,-16,13,22,-18,-9,-13,15,
          5,-17,9,18,-7,4,0,-12,18,-15,-20,-9,7,5,-12][pose]
    for side in (1,-1):
        for j in range(6):
            a=x+side*(76-j*6)
            b=y-111+flap+j*14+bob
            for pad,col in [(3,ink),(0,'fff5d9' if j%2==0 else 'bad6ee')]:
                poly(col,x,y-54,a-side*12,b+19+pad,a+side*pad,b-pad,
                     a-side*16,b+7-pad,x,y-82)
            line('8591bb',2,a-side*7,b+9,x+side*20,y-66)
        for j in range(4):
            oval(x+side*(23+j*5),y-70+flap//2-j*4,11-j,13-j,'a9cbea')
            oval(x+side*(23+j*5),y-73+flap//2-j*4,10-j,11-j,cream)


def cobra(x,y,pose,lean,bob,extend):
    dark,fur,sun,shade,cloth,light,sash=palettes[7]
    strike=pose in (9,10,12,13,18,22,23) or pose>=25
    hx=x+(int(53*extend) if strike else lean+int(5*sin(pose*1.6)))
    hy=y+{9:-64,10:-77,12:-41,13:-90,18:-106,15:-56,22:-39,23:-51}.get(pose,-99+bob)
    if pose>=25:
        # A cobra leads with its hood or whips the tip of its tail forward.
        dx,dy=[(54,29),(49,94),(56,57),(43,38),(53,76),(52,102),(46,46),
               (51,60),(-12,93),(49,79),(32,103),(47,50),(51,69),(5,78),(42,105)][pose-25]
        hx=x+int(dx*extend)
        hy=y-dy
    if strike: hy=round((y-99)*(1-extend)+hy*extend)
    # A single winding spine flows from the tapered tail to the hood.
    path=[]
    for j in range(96):
        t=j/95
        if t<.44:
            q=t/.44
            u=x-81+116*q
            v=y-13-24*(1-q)**3-6*sin(q*pi*2)
            if pose==24: v-=58*(1-q)**2  # inverted tail strike
            if pose==20: u+=34*(1-q)
            if pose in (33,38):
                u+=extend*153*(1-q)
                v-=extend*(1-q)*(36 if pose==33 else 0)
            w=min(12,2+int(23*q))
        else:
            q=(t-.44)/.56
            u=x+35*(1-q)+(hx-x)*q-54*sin(q*pi)
            v=y-14+(hy-y+14)*q
            w=12
        path.append((int(u),int(v),w))
    for outline in [True,False]:
        for j,(u,v,w) in enumerate(path):
            if outline:
                oval(u,v,w+2,w+2,ink)
            else:
                oval(u,v,w,w,fur if j%14>4 else dark)
                if j>=44:
                    oval(u+4,v,w-5,w-4,sun if j%5 else 'ffcd69')
    for j in range(3):
        oval(hx-9,hy+17+j*7,23-j*4,16,ink)
        oval(hx-9,hy+17+j*7,21-j*4,14,shade)
        oval(hx-9,hy+17+j*7,16-j*4,12,cloth)
    line(sash,4,hx-23,hy+29,hx-5,hy+35,hx+7,hy+27)
    head(hx,hy,7,strike)


# New contact poses, indexed 25..39 in the rig and 35..49 on the sheet.
# Hip drop, lean, rear and front knee/ankle, far and near elbow/wrist.
techniques=[
    (17,-9, (-18,-15,-35,-6),(33,-16,71,-9), (24,9,38,-7),(-20,17,-32,37)),  # sweep
    (-3,-13,(-9,-25,-22,-6),(24,-75,51,-108),(22,7,34,-5),(-27,6,-45,17)), # axe heel
    (6,15, (-22,-21,-44,-6),(27,-28,36,-6), (27,-7,49,-14),(26,8,48,13)),  # twin palm
    (14,30,(-17,-18,-43,-6),(29,-21,23,-6), (-3,5,-27,-6),(-25,7,-46,-6)), # shoulder charge
    (2,12, (-23,-19,-35,-6),(26,-31,35,-6), (32,-7,53,-25),(26,6,51,-1)),  # double claw
    (-6,3, (-15,-23,-25,-6),(30,-54,17,-32),(30,-15,49,-41),(7,21,28,8)), # rising hook
    (7,18, (-20,-19,-34,-6),(33,-22,27,-6), (27,12,44,32),(13,22,39,42)),  # ground smash
    (0,-21,(-27,-22,-48,-39),(30,-58,65,-67),(20,13,31,-5),(-22,17,-34,27)), # split
    (0,10, (32,-55,67,-67),(36,-34,70,-40),(-10,14,-28,5),(-32,5,-58,-3)), # twin kicks
    (-3,15,(-21,-33,-42,-23),(41,-54,24,-29),(31,-5,47,-21),(-20,17,-32,6)), # knee
    (0,3, (-23,-23,-41,-6),(28,-27,44,-6), (32,-16,56,-42),(-34,-12,-53,-40)), # roar
    (0,18,(-28,-54,-53,-66),(-25,-26,-52,-28),(26,5,50,8),(20,14,44,22)), # plank dive
    (7,-6,(-23,-24,-39,-6),(31,-28,44,-6), (34,6,57,14),(18,-6,40,-23)), # guard break
    (12,-12,(-21,-23,-31,-6),(36,-23,68,-31),(-12,12,-35,7),(-18,20,-28,40)), # low slide
    (-1,-5,(-22,-29,-38,-6),(16,-57,40,-79),(29,4,54,-7),(-22,-6,-37,-29)), # star
]

def fighter(kind,pose,extend=1):
    pal=palettes[kind]
    dark,fur,sun,shade,cloth,light,sash=pal
    if pose>=25:
        bob,lean=techniques[pose-25][:2]
    else:
        bob=[0,-2,-3,-1,0,3,0,-2,6,3,1,2,-2,-3,3,9,-6,5,-11,14,0,-5,-3,-1,-5][pose]
        lean=[0,0,0,0,4,3,5,3,-7,11,16,-3,-6,-10,-14,-9,0,-4,4,12,12,0,-11,16,12][pose]
    if extend<1:
        kick=pose in (12,13,25,26,32,33,34,38,39)
        bob=round((2 if kick else 6)*(1-extend)+bob*extend)
        lean=round((-3 if kick else -7)*(1-extend)+lean*extend)
    bx,by=89,142
    hx,hy=bx+lean//3,by-39+bob
    sx,sy=hx+lean,hy-25
    rear=(-18,-28,-27,-6)
    front=(21,-27,28,-6)
    back=(23,9,31,-13)
    hand=(-15,14,5,-3)
    if 4<=pose<=7:
        rear,front=[
            ((-9,-22,-29,-10),(21,-28,28,-6)),
            ((6,-24,-10,-17),(12,-23,8,-6)),
            ((16,-27,26,-6),(-16,-28,-26,-13)),
            ((14,-25,7,-6),(9,-28,-10,-15))][pose-4]
        hand=(-13,9,8,-6)
    if pose==8: hand=(-19,15,-9,8)
    if pose==9: back=(34,1,64,-2)
    if pose==10: hand=(26,3,56,-6)
    if pose==11: front=(21,-51,9,-32)
    if pose==12: front=(35,-39,70,-34)
    if pose==13: front=(33,-65,71,-85)
    if pose==14:
        hand=(-23,4,-35,-6)
        back=(26,12,35,3)
    if pose==15:
        rear=(-12,-11,-30,-6)
        front=(26,-19,21,-6)
        hand=(0,16,23,23)
        back=(28,15,37,29)
    if pose==16: hand=(-26,-12,-29,-41)
    if pose==17:
        hand=(-20,16,-8,14)
        back=(28,5,32,-17)
    if pose==18:
        hand=(28,-8,57,-29)
        front=(27,-53,18,-34)
        rear=(-22,-36,-25,-14)
    # Crouch, somersault tuck, open guard, flying kick, diving punch,
    # and a heel extended behind the hip at the top of a backflip.
    if pose==19:
        rear=(-19,-19,-34,-6)
        front=(29,-25,19,-6)
        hand=(-29,5,-46,-6)
        back=(26,11,34,-8)
    if pose==20:
        rear=(13,-64,31,-43)
        front=(30,-56,9,-35)
        hand=(-9,22,16,17)
        back=(29,13,29,-5)
    if pose==21:
        rear=(-22,-30,-44,-40)
        front=(30,-58,17,-34)
        hand=(-27,9,-48,2)
        back=(22,13,35,-6)
    if pose==22:
        rear=(-19,-25,-39,-38)
        front=(34,-45,72,-39)
        hand=(-26,7,-46,-5)
        back=(25,11,32,-7)
    if pose==23:
        rear=(-26,-31,-49,-46)
        front=(25,-45,15,-23)
        hand=(23,12,51,21)
        back=(-12,18,-26,2)
    if pose==24:
        rear=(-29,-64,-63,-86)
        front=(29,-43,15,-22)
        hand=(-16,19,6,14)
        back=(27,13,43,2)
    if pose>=25:
        rear,front,back,hand=techniques[pose-25][2:]
    if extend<1:
        def blend(start,end):
            return tuple(round(a+(b-a)*extend) for a,b in zip(start,end))
        back=blend((23,9,31,-13),back)
        hand=blend((-19,15,-9,8),hand)
        front=blend((21,-51,9,-32) if kick else (21,-27,28,-6),front)
        rear=blend((-18,-28,-27,-6),rear)
    if kind==7:
        cobra(bx,by,pose,lean,bob,extend)
        return
    if kind==6:
        wings(bx,by,pose,bob)
    if kind in (2,8,12,15) and pose<25:
        hand=(hand[0]-11,hand[1]+4,hand[2]-14,hand[3]+3) if pose not in (10,18,23) else hand
        back=(back[0]+7,back[1],back[2]+9,back[3]) if pose!=9 else back
    # Tails, shell and haunches.
    if kind==1:
        oval(hx-20,hy,12,11,ink)
        oval(hx-20,hy,10,9,cream)
    elif kind==13:
        oval(hx-19,hy-19,29,38,ink)
        oval(hx-19,hy-19,26,35,'ffe282')
        oval(hx-21,hy-20,23,32,'29533e')
        for x,y in [(-34,-36),(-37,-16),(-30,2),(-21,-25)]:
            oval(hx+x,hy+y,6,9,'558c40')
    elif kind in (2,8,10,11,12): pass
    elif kind==14:
        poly(ink,hx+4,hy-6,hx-13,hy-19,bx-43,by-17,bx-83,by-9,bx-67,by-3,bx-19,by-8)
        poly(fur,hx,hy-7,hx-12,hy-15,bx-42,by-14,bx-75,by-8,bx-65,by-6,bx-21,by-11)
    elif kind==6:
        for i in range(3):
            x=hx-50-i*6
            y=hy+4-i*11
            poly(ink,hx,hy,x,y,x+14,y+16,hx,hy+8)
            poly('b2cfe7',hx-8,hy,x+4,y+2,x+15,y+13,hx-7,hy+7)
    else:
        width={0:14,3:5,4:6,5:7,9:11,15:5}[kind]
        wag=round(4*sin(pose*1.6))
        for outline in [True,False]:
            for i in range(25):
                t=i/24
                x=hx-12-int(46*t+6*sin(3*t))
                y=hy+int(13*sin(t*4.5)-t*(14+wag))
                w=width+2 if outline else width
                col=dark if (i//4)%2 else fur
                if kind==5 and col==dark: col=ink
                if kind==0: col=cream if i>=18 else fur
                if kind==9: col=sun if i>=17 else fur
                if kind==4: col=cream if i>=19 else fur
                if kind==15: col=dark if i>=19 else fur
                oval(x,y,w,w,ink if outline else col)
                if not outline: oval(x,y-4,w-5,w-5,sun if col==fur else col)
    def leg(p,far):
        limb((hx,hy),(bx+p[0],by+p[1]),(bx+p[2],by+p[3]),True,far,pal)
    def arm(p,far):
        limb((sx+(10 if far else -9),sy),(sx+p[0],sy+p[1]),(sx+p[2],sy+p[3]),False,far,pal)
        if kind in (0,3,5,6,8,9,15) and (pose==9 and far or pose in (10,18,23) and not far or pose in (29,31,36)):
            size=8 if kind in (5,6,8,15) else 6
            for j in range(3):
                u,v=sx+p[2]+5,sy+p[3]-6+j*5
                poly(ink,u-1,v-2,u+size+2,v-5,u+size-1,v+2,u+4,v+3,u-1,v+3)
                poly('ffce48' if kind==6 else white,u,v-1,u+size,v-3,u+size-2,v,u,v+2)
    leg(rear,True)
    leg(front,False)
    arm(back,True)
    poly(ink,sx-17,sy-7,sx+14,sy-7,hx+21,hy+10,hx-23,hy+10)
    poly(cloth,sx-15,sy-5,sx+12,sy-5,hx+18,hy+7,hx-20,hy+7)
    poly(shade,sx-15,sy-4,hx+4,hy+6,hx-20,hy+7)
    line(light,4,sx-8,sy-5,hx+7,hy-4)
    line(ink,6,sx+13,sy-3,hx-6,hy-1)
    line(cream,3,sx+13,sy-3,hx-6,hy-1)
    rect(hx-18,hy-4,36,7,ink)
    rect(hx-17,hy-3,34,3,sash)
    line(ink,6,hx+6,hy,hx-8,hy+13)
    line(sash,3,hx+6,hy,hx-8,hy+13)
    if kind in (2,8,12,15):
        w=34 if kind==2 else 29
        oval(hx,hy-8,w+3,31,ink)
        oval(hx,hy-8,w,29,cloth)
        oval(hx+5,hy-7,w-7,25,cream if kind==2 else light)
        line(ink,6,hx-29,hy+1,hx-9,hy+9,hx+17,hy+9,hx+30,hy+2)
        line(sash,3,hx-29,hy+1,hx-9,hy+9,hx+17,hy+9,hx+30,hy+2)
        oval(hx+9,hy+8,6,6,ink)
        rect(hx+6,hy+5,6,6,sash)
    # Trailing scarf
    wave=int(4*sin(pose*1.8))
    for w,col in [(10,ink),(6,sash),(2,cream)]:
        if kind in (2,4,6,8,9,10,12,13,14,15): continue
        line(col,w,sx,sy-4,sx-21,sy-3,sx-39,sy-14+wave,sx-58,sy-12+2*wave)
    # Smaller heads on the long-limbed fighters. Leave a thick neck under the jaw.
    oval(sx+4,sy-7,13,9,ink)
    oval(sx+4,sy-8,11,8,dark)
    portrait(sx+4,sy-23,kind,pose>=22 or pose in (9,10,12,13,18))
    if kind in (0,3,5,6,9,15) and pose<8: hand=(-18,11,-11,2)
    if kind==4 and pose<8: hand=(-23,14,-10,8)
    arm(hand,False)


def portrait(x,y,kind,attacking):
    global im,d
    base=im
    canvas((96,96),scale=S)
    head(48,48,kind,attacking)
    width=round(S*96*(1 if kind in (2,8,12,15) else .88))
    base.alpha_composite(im.resize((width,width),Image.Resampling.LANCZOS),(x*S-width//2,y*S-width//2))
    im=base
    d=ImageDraw.Draw(im)


def shade_sprite(frame):
    # Use the silhouette and local pigment changes to shade rounded surfaces.
    # The key light is above the leading shoulder, with a warm rim on the fur.
    frame=frame.resize((384,304),Image.Resampling.LANCZOS)
    alpha=frame.getchannel('A')
    lum=Image.new('L',frame.size)
    lum.paste(frame.convert('L'),mask=alpha)
    rgb=np.array(frame.convert('RGB'),dtype=np.float32)
    def slope(layer,r):
        height=np.asarray(layer.filter(ImageFilter.GaussianBlur(r)),dtype=np.float32)/255
        dy,dx=np.gradient(height)
        return (dy-.7*dx)*r
    key=slope(alpha,10)*1.3+slope(lum,5)*1.4+slope(lum,2)*.9
    shade=np.clip(.91+key,.44,1.26)
    rgb=rgb*shade[...,None]+np.maximum(key,0)[...,None]*[76,51,30]
    rim=np.maximum(0,slope(alpha,2.1))
    rgb+=rim[...,None]*[222,149,75]
    rgb+=np.maximum(0,-key)[...,None]*[4,6,26]
    image=Image.fromarray(np.uint8(np.clip(rgb,0,255)))
    image.putalpha(alpha)
    return image


def sprites():
    portraits=Image.new("RGBA",(140,len(palettes)*140))
    frames=[(p,1) for p in range(19)]
    frames.extend((p,t) for p in (9,10,12,13,18) for t in (.34,.72))
    frames.extend((p,1) for p in range(19,25))
    frames.extend((p,t) for t in (1,.56) for p in range(25,40))
    for k in range(len(palettes)):
        sheet=Image.new("RGBA",(384*35,304*2))
        for index,(pose,extend) in enumerate(frames):
            canvas((192,152),scale=4)
            fighter(k,pose,extend)
            frame=shade_sprite(im)
            sheet.paste(frame,(384*(index%35),304*(index//35)))
            if pose==0:
                y=8 if k==7 else 32
                portraits.paste(frame.crop((118,y,258,y+140)),(0,140*k))
        save_art(sheet,f'animal{k}.png')
    save_art(portraits,'fighters.png')
    canvas((64,64))
    oval(32,32,31,31,ink)
    oval(32,32,29,29,'ffac36')
    oval(32,32,26,26,'b03635')
    head(30,35,0)
    save_art(im,'sunpaw.ico',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64)])



def logo():
    from PIL import ImageFilter
    # Slanted hand-lettering with a dark extrusion and a rim of sunlight.
    letters={
        'S': ['0111111','1111111','1100000','1111110','0111111','0000011','1111111','1111110'],
        'U': ['1100011']*6+['1111111','0111110'],
        'N': ['1100011','1110011','1111011','1111011','1101111','1101111','1100111','1100011'],
        'P': ['1111110','1111111','1100011','1100011','1111111','1111110','1100000','1100000'],
        'A': ['0011100','0111110','1110111','1100011','1111111','1111111','1100011','1100011'],
        'W': ['1100011','1100011','1100011','1101011','1101011','1111111','1111111','0110110'],
        'D': ['1111100','1111110','1100111','1100011','1100011','1100111','1111110','1111100'],
        'O': ['0111110','1111111']+['1100011']*4+['1111111','0111110'],
        'J': ['0011111','0011111']+['0000110']*3+['1100110','1111110','0111100'],
    }
    canvas((368,130))
    for word,scale,top in [('SUNPAW',7,9),('DOJO',4,80)]:
        mask=Image.new('L',im.size)
        draw=ImageDraw.Draw(mask)
        for k,ch in enumerate(word):
            for j,row in enumerate(letters[ch]):
                for i,bit in enumerate(row):
                    if bit=='0': continue
                    y=top+j*scale
                    for v in range(scale):
                        x=(368-(len(word)*8-1)*scale)//2+(k*8+i)*scale+(4*scale-j*scale-v)//4
                        draw.line((x,y+v,x+scale-1,y+v),255)
        rim=mask.filter(ImageFilter.MaxFilter(11))
        for y in range(0,8): im.paste('#'+ink,(0,y,368,y+130),rim)
        for y in range(2,7): im.paste('#962336',(0,y,368,y+130),mask)
        im.paste('#fff6bf',(0,0,368,130),mask)
        for y in range(top+2,top+8*scale):
            t=(y-top)/(scale*8)
            col=(mix('fff79c','ffcb32',t*2) if t<.5 else mix('ffa924','ff6424',(t-.5)*2)) if scale==7 else mix('ffffff','ffdf92',t)
            im.paste('#'+col,(0,y,368,y+1),mask.crop((0,y-2,368,y-1)))
        for y in range(top+8*scale,top+8*scale+2):
            im.paste('#a82432',(0,y,368,y+1),mask.crop((0,y-2,368,y-1)))
    for k in (-1,1):
        for y,w in [(86,74),(96,58),(106,40)]:
            x=184+k*71
            poly(ink,x,y-4,x+k*w,y-4,x+k*(w-11),y+5,x,y+5)
            poly('ffbc33',x,y-2,x+k*(w-7),y-2,x+k*(w-12),y+2,x,y+2)
    save_art(im,'logo.png')


if __name__ == '__main__':
    landscape()
    weather_arenas()
    sprites()
    logo()
