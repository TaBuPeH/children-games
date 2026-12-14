"""Generate Egg Shift's original pixel art. Run from the project root with Pillow."""
from PIL import Image, ImageDraw, ImageOps, ImageFilter
import random, math
random.seed(43)
R = random.randint
ink = '211b3c'
cream = 'fff6d8'
def start(w,h):
    global im,d
    im = Image.new("RGBA",(w,h))
    d = ImageDraw.Draw(im)
def save(name):
    im.save('art/'+name+'.png')
def box(c,*a): d.rectangle(a,'#'+c)
def oval(c,*a): d.ellipse(a,'#'+c)
def poly(c,*a): d.polygon(a,'#'+c)
def line(c,*a,w=1): d.line(a,'#'+c,w)
def mix(a,b,t):
    return ''.join('%02x'%round(int(a[i:i+2],16)*(1-t)+int(b[i:i+2],16)*t) for i in [0,2,4])

start(480,270)
stops=[(0,'252054'),(57,'714887'),(99,'db717f'),(138,'ffbf7a'),(190,'ffdd98')]
for (y0,a),(y1,b) in zip(stops,stops[1:]):
    for y in range(y0,y1):
        line(mix(a,b,(y-y0)//3*3/(y1-y0)),0,y,479,y)
for _ in range(120):
    x,y=R(0,479),R(3,88)
    line(random.choice(['ffcda6','c389a9','ffebc1']),x,y,x+int(R(0,4)==1),y)
for x,y in [(107,29),(318,35),(151,64),(84,51),(260,49),(400,45),(185,14),(277,8)]:
    line('ffbc92',x-2,y,x+2,y)
    line('ffbc92',x,y-2,x,y+2)
    box('fff6bf',x,y,x,y)
for a,c in [(27,'834e86'),(23,'99578a'),(19,'bd6c8c'),(15,'ffe4a3'),(13,'fff3c1')]:
    oval(c,366-a,50-a,366+a,50+a)
for x,y,r in [(355,51,2),(361,56,3),(361,43,1),(371,41,2),(366,57,1)]:
    oval('ffdf9a',x-r,y-r,x+r,y+r)
for x,y,w in [(28,39,48),(107,76,45),(204,89,29),(315,77,52),(391,65,41),(293,92,32),(74,93,26)]:
    c=mix('884f89','ffad80',(y-39)/60)
    for i in range(9):
        xx=x+R(-w,w);r=R(6,16)
        oval(c,xx-r,y-R(4,13),xx+r,y)
    box(c,x-w-19,y-2,x+w+20,y+2)
    line('ffb787',x-w-6,y+3,x+w+12,y+3)
    line(c,x-w//2,y+6,x+w+3,y+6)
for i,(y,c,peak) in enumerate([(133,'bf6581',30),(153,'874e78',36),(169,'563e69',20),(182,'3d3458',10)]):
    for x in range(480):
        v=int(y+6*math.sin(x/17+i*11)+peak*math.sin(x/55+i*3.4))
        line(c,x,v,x,223)
        if i>=2 and R(0,6)==0:
            h=R(3,13)
            poly(c,x-4,v+4,x,v-h,x+4,v+4)
# Windmill on the ridge
for x,y in [(307,130)]:
    poly('683e66',x-9,y+33,x-4,y,x+4,y,x+9,y+33)
    poly('472f59',x-8,y+1,x,y-10,x+8,y+1)
    box('ffb571',x-1,y+8,x+1,y+12)
    box('ffb571',x-2,y+22,x+2,y+29)
    for a in range(4):
        t=a*math.pi/2+.49
        def pos(u,v):return round(x+u*math.cos(t)-v*math.sin(t)),round(y+u*math.sin(t)+v*math.cos(t))
        line('482f56',x,y,*pos(24,0))
        poly('58355c',*pos(8,0),*pos(24,0),*pos(24,4),*pos(8,4))
    oval('ffc582',x-1,y-1,x+1,y+1)
for x in [85,114,133,153,357,378,396,411]:
    h=R(35,65)
    for y in range(196-h,204,6):
        w=int((y-196+h)/4)+2
        poly('373253',x-w,y+3,x,y-13,x+w,y+3)
for y in [193,204]:
    box('302b4d',0,y,480,y+4)
    line('89617a',0,y,480,y)
for x in range(0,480,22):
    poly('302b4d',x,214,x,188,x+3,185,x+6,188,x+6,214)
    line('89617a',x,188,x+3,185,x+6,188)
for x in range(480):
    y=int(215+2*math.cos(x/27))+R(-2,2)
    line('244259',x,y-3,x,269)
    line('528270',x,y-6,x,y-4)
    if R(0,4)==1:line('81a56d',x,y-6,x-2,y-9)
for i in range(500):
    x,y=R(0,480),R(215,269)
    line(random.choice(['386065','406d67','263453','302947']),x,y,x+R(1,6),y)
for i in range(52):
    x,y=R(0,479),R(214,255)
    if 156<x<325:continue
    line('659573',x,y,x,y-5)
    line('659573',x,y-1,x+2,y-3)
    oval(random.choice(['ffe88b','fc8b71','ffa868']),x-1,y-7,x+1,y-5)
# Wooden henhouses and brass-edged conveyor rails
def plank(x,y,w,h):
    box(ink,x,y,x+w,y+h)
    box('7d3745',x+2,y+1,x+w-2,y+h-2)
    line('b25243',x+2,y+1,x+w-2,y+1,w=2)
    for _ in range(4):
        xx=x+R(3,w-11); yy=y+R(3,h-2)
        line('602c41',xx,yy,xx+R(3,8),yy)
for y in range(42,219,13):plank(-5,y,65,14)
for x in [4,51]:
    box(ink,x,48,x+8,218)
    box('bd5944',x+2,49,x+6,217)
    line('fa9658',x+6,49,x+6,217)
for y in [81,161]:
    box(ink,10,y-35,51,y)
    box('47203a',14,y-28,48,y)
    box('5b2839',14,y-18,48,y)
    for _ in range(55):
        x=R(10,55);yy=y-R(0,4)
        line(random.choice(['ffde82','da743d','ffae49']),x,yy,x+R(-6,6),yy-R(0,6))
    plank(-6,y,69,12)
    box('ffb05b',0,y+1,60,y+2)
    for x in [6,53]:box('fcc27b',x,y+5,x+2,y+7)
    poly(ink,54,y,168,y+35,168,y+46,54,y+11)
    poly('944039',56,y+2,166,y+37,166,y+43,56,y+9)
    line('e1793d',56,y+6,166,y+41,w=3)
    line('ffdc7e',55,y+2,166,y+37,w=2)
    for x in range(65,166,14):
        yy=y+round((x-54)*35/114)+7
        box('652d39',x,yy-1,x+2,yy+1)
        box('ffbd60',x,yy-1,x+1,yy)
    box(ink,161,y+35,169,y+47)
    box('ac5042',163,y+37,167,y+45)
    box('ffcc69',163,y+37,167,y+39)
for y in [45,124]:
    poly(ink,0,y,0,y-19,32,y-23,69,y-7,69,y+1)
    poly('b13844',0,y-4,0,y-16,32,y-20,66,y-6,66,y-3)
    line('ff8152',0,y-15,32,y-19,66,y-6,w=3)
    for x in range(0,61,11):line('78283e',x,y-4,x+5,y-11)
    line('f25841',0,y-4,65,y-4)
# Mirror just the building and ramps
im.paste(ImageOps.mirror(im.crop((0,21,70,219))),(410,21))
for y in [81,161]:
    for x in range(70,170):
        yy=y+round((x-54)*35/114)
        im.paste(im.crop((x,yy-1,x+1,yy+14)),(479-x,yy-1))
save('farm')

# Left-facing wolf. The paws and basket are movable.
start(116,120)
def shape(c,*a):
    poly(c,*a)
    line(ink,*a,*a[:2],w=2)
def ellipse(c,x,y,u,v):
    oval(ink,x-2,y-2,u+2,v+2)
    oval(c,x,y,u,v)
fur='576998'
light='94b2cd'
shade='3b416e'
white='ffe7bd'
shape(shade,63,89,80,87,91,74,94,77,104,57,108,66,114,60,112,86,106,84,108,91,95,101,80,103,71,100)
poly(fur,80,91,94,78,101,72,105,87,95,94,82,97)
poly(white,94,78,104,60,108,69,112,64,111,83,104,81,105,86,100,83,96,86)
ellipse(shade,34,73,71,105)
ellipse(fur,32,55,72,94)
oval(white,34,59,57,92)
poly(cream,36,64,54,67,48,70,53,75,47,74,45,82,37,77)
for x in [30,56]:
    shape(shade,x+4,94,x+19,92,x+20,110,x+17,114,x-3,114,x-4,109,x+3,105)
    poly(white,x-2,109,x+5,106,x+12,106,x+17,112,x-2,112)
    line('bb8880',x+3,110,x+3,112)
# Red neck scarf
shape('bd3649',65,55,78,56,94,47,91,57,96,61,83,61,73,67,62,63)
poly('ff7046',71,57,83,55,91,50,87,56,76,61)
shape('cf3144',28,54,70,49,72,62,58,66,45,72,31,64)
poly('ff7349',31,56,66,52,66,57,43,65)
line('ffbd68',45,69,66,61,w=2)
# Tufted ears, cheek ruffs, muzzle
shape(fur,22,34,20,5,24,3,44,17,55,14,60,16,79,2,82,3,78,34,85,42,79,42,84,51,74,49,72,55,61,60,42,61,26,54,14,42)
poly(light,22,7,24,5,44,19,33,19,24,30)
poly('c57678',25,12,35,20,26,27)
poly(light,58,20,80,4,77,29,75,17,67,23)
poly('c57678',64,22,75,13,72,31)
poly(shade,64,28,76,30,82,40,75,38,78,46,68,43)
poly(white,21,34,28,26,37,28,42,43,49,39,63,38,73,42,66,43,77,47,68,48,69,52,59,58,36,58,22,51)
poly(cream,23,43,50,47,63,44,59,49,63,49,53,55,28,53)
for x,y in [(27,31),(47,30)]:
    oval(cream,x-3,y-2,x+7,y+11)
    oval(ink,x-2,y,x+4,y+11)
    box('ffffff',x-1,y+1,x+1,y+3)
    line(ink,x-3,y-5,x+4,y-6,w=2)
box('ed9075',56,43,62,45)
shape(cream,36,43,18,40,13,46,22,56,32,60,44,58,50,53)
poly(cream,30,41,46,45,53,49,46,54,32,55)
ellipse(ink,12,39,24,46)
box('9092aa',14,40,19,41)
line(ink,23,51,30,53,37,52,40,50,w=2)
line(ink,29,52,29,49)
save('wolf')
im.crop((4,0,88,84)).resize((256,256),Image.Resampling.NEAREST).save('art/wolf.ico',sizes=[(16,16),(32,32),(48,48),(256,256)])
start(52,29)
shape('b45832',3,5,48,5,43,24,38,27,13,27,8,24)
for i in range(3):
    for j in range(5):
        x=6+j*8+i+(i%2)*2;y=9+i*5
        box('e58638',x,y,x+5,y+3)
        line('ffc85b',x,y,x+5,y)
box(ink,0,0,51,8)
box('e78431',2,2,49,6)
box('ffe58a',2,2,49,3)
for x in range(5,50,8):line('a74a36',x,6,x+2,4)
save('basket')
start(40,34)
shape('e2a56f',14,26,3,21,0,13,7,15,4,8,16,14)
ellipse(white,8,11,33,29)
oval(cream,9,10,31,24)
ellipse('ec443e',21,2,30,9)
ellipse('ec443e',28,4,34,10)
ellipse(cream,19,8,34,22)
poly(cream,19,16,30,21,19,25,11,18)
oval(ink,28,12,30,15)
oval('f87c59',24,16,28,18)
poly('faad31',33,15,39,17,33,19)
line(ink,10,17,13,21,18,22,21,20)
line('ffae39',17,31,17,33,14,33,w=2)
line('ffae39',25,31,25,33,22,33,w=2)
save('hen')
for name,col,mid,lo in [('egg','fffbe4','ffedba','e0a375'),('gold','fff483','ffbd25','f27621')]:
    start(17,21)
    ellipse(lo,2,2,14,18)
    oval(mid,2,2,13,16)
    oval(col,3,2,12,14)
    box('ffffff',5,5,7,8)
    if name=='gold':
        poly('fffadb',9,4,10,9,14,10,10,11,9,16,8,11,4,10,8,9)
    save(name)
start(18,16)
shape('fa4e5e',1,3,3,1,6,1,9,4,12,1,15,1,17,3,17,7,9,15,1,7)
box('ffbeb0',4,3,6,5)
line('b52f55',6,10,9,13,15,7,w=2)
save('heart')

# 5 by 7 pixel lettering shared by the signs and the HUD.
glyphs = {
'A':[14,17,17,31,17,17,17], 'B':[30,17,17,30,17,17,30],
'C':[15,16,16,16,16,16,15], 'D':[30,17,17,17,17,17,30],
'E':[31,16,16,30,16,16,31], 'F':[31,16,16,30,16,16,16],
'G':[15,16,16,23,17,17,15], 'H':[17,17,17,31,17,17,17],
'I':[31,4,4,4,4,4,31], 'J':[7,2,2,2,2,18,12],
'K':[17,18,20,24,20,18,17], 'L':[16,16,16,16,16,16,31],
'M':[17,27,21,21,17,17,17], 'N':[17,25,25,21,19,19,17],
'O':[14,17,17,17,17,17,14], 'P':[30,17,17,30,16,16,16],
'Q':[14,17,17,17,21,18,13], 'R':[30,17,17,30,20,18,17],
'S':[15,16,16,14,1,1,30], 'T':[31,4,4,4,4,4,4],
'U':[17,17,17,17,17,17,14], 'V':[17,17,17,17,17,10,4],
'W':[17,17,17,21,21,21,10], 'X':[17,17,10,4,10,17,17],
'Y':[17,17,10,4,4,4,4], 'Z':[31,1,2,4,8,16,31],
'0':[14,17,19,21,25,17,14], '1':[4,12,4,4,4,4,14],
'2':[14,17,1,2,4,8,31], '3':[30,1,1,14,1,1,30],
'4':[2,6,10,18,31,2,2], '5':[31,16,16,30,1,1,30],
'6':[14,16,16,30,17,17,14], '7':[31,1,2,4,8,8,8],
'8':[14,17,17,14,17,17,14], '9':[14,17,17,15,1,1,14],
'+':[0,4,4,31,4,4,0], '-':[0,0,0,31,0,0,0],
'/':[1,1,2,4,8,16,16], '!':[4,4,4,4,4,0,4],
'.':[0,0,0,0,0,6,6], ' ':[0]*7}
def letters(s,x,y,scale,c,bold=0):
    for char in s:
        for j,row in enumerate(glyphs[char]):
            for i in range(5):
                if row & (16>>i):
                    u=x+i*scale;v=y+j*scale
                    box(c,u,v,u+scale-1+bold,v+scale-1+bold)
        x+=6*scale+bold
for name,color in [('light',cream),('dark',ink),('yellow','ffe282')]:
    start(96*6,7)
    for k in glyphs: letters(k,6*(ord(k)-32),0,1,color)
    save(name)
start(250,61)
letters('EGG SHIFT',10,10,4,cream,2)
mask=im.getchannel('A')
outer=mask.filter(ImageFilter.MaxFilter(9))
def layer(c,offset,alpha):
    im.paste('#'+c,(0,offset,im.width,im.height+offset),alpha)
layer(ink,7,outer)
layer(ink,0,outer)
layer('af3743',5,mask)
layer('f27337',3,mask)
layer('ffd052',1,mask)
layer('ffed93',0,mask)
layer(cream,0,mask)
for y in range(11,40):
    for x in range(250):
        if mask.getpixel((x,y)):
            color=mix(cream,'f7c68c',(y-10)/29) if x<96 else mix('fff495','ff9b27',(y-10)/29)
            box(color,x,y,x,y)
save('logo')
