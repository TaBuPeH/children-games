"""Original Vault Wing pixel artwork. Regenerate with build.ps1 -Art (Pillow)."""
from PIL import Image, ImageDraw, ImageOps, ImageFilter
import math, random
random.seed(318)
R = random.randint
def start(w,h):
    global im,d
    im=Image.new("RGBA",(w,h))
    d=ImageDraw.Draw(im)
def save(name):
    im.save('art/'+name+'.png')
def col(c): return '#'+c if isinstance(c,str) else c
def rect(c,*a): d.rectangle(a,col(c))
def line(c,*a,w=1): d.line(a,col(c),w)
def poly(c,*a): d.polygon(a,col(c))
def ellipse(c,*a): d.ellipse(a,col(c))
def mix(a,b,t):
    t=max(0,min(1,t))
    return ''.join('%02x'%round(int(a[i:i+2],16)*(1-t)+int(b[i:i+2],16)*t) for i in [0,2,4])
def glow(x,y,r,c,strength):
    m=Image.new("RGBA",(r*2+1,r*2+1))
    md=ImageDraw.Draw(m)
    for i in range(r,0,-1):
        md.ellipse((r-i,r-i,r+i,r+i),'#'+c+'%02x'%round(strength*(1-i/r)**2))
    im.alpha_composite(m,(x-r,y-r))
def mirror():
    w,h=im.size
    im.paste(ImageOps.mirror(im.crop((0,0,w//2,h))),(w-w//2,0))
def outline(n=1,c='080f21'):
    global im,d
    ink=Image.new("RGBA",im.size,'#'+c)
    ink.putalpha(im.getchannel('A').filter(ImageFilter.MaxFilter(2*n+1)))
    ink.alpha_composite(im)
    im=ink
    d=ImageDraw.Draw(im)

# The distant breach, flooded ruins and a succession of broken arches.
start(640,360)
for y in range(360):
    line(mix('5bbaba','132746',(y-18)/175),0,y,639,y)
glow(320,48,195,'9bffe3',170)
for i in range(110):
    x=R(42,589); y=R(35,110)
    line(mix('468c97','69b5ad',R(0,4)*.25),x,y,x+R(3,30),y)
for layer in range(3):
    body=['347284','23526b','183755'][layer]
    lit=['3e8590','2b6977','22536b'][layer]
    x=0
    while x<640:
        w=R(10,26)+layer*6
        y=int(105+layer*34-R(0,46)-abs(x-320)*.22)
        rect(body,x,y,x+w,220)
        rect(body,x+3,y-R(2,12),x+w-5,y)
        line(lit,x+w,y,x+w,204)
        if R(0,2)==0:
            line(body,x+6,y,x+6,y-R(13,44))
            rect(body,x+4,y-15,x+8,y-5)
        for k in range(2,9):
            b=y+R(1,63)
            rect(lit,x+2,b,x+R(3,w-1),b+1)
        for j in range(8):
            b=y+R(3,52); a=x+R(2,w-3)
            rect(random.choice([lit,lit,lit,'638889','ab8168']),a,b,a+1,b+R(1,3))
        x+=w+R(0,6)
    for x in range(75,610,108):
        y=86+layer*34
        d.arc((x,y,x+115,y+126),181,359,'#'+body,6)
        line(body,x,y+60,x,210,w=8)
        line(body,x+110,y+60,x+110,210,w=8)
for y in range(178,360):
    color=mix('162f4b','0e172e',(y-178)/123)
    line(color,0,y,640,y)
for i in range(600):
    x=R(0,638); y=R(189,359)
    line(mix('1c3951','0e192e',(y-180)/146),x,y,x+R(3,25),y)
for i in range(3):
    # Overhead aqueducts.
    r=125+i*65; cy=119+28*i
    for a in range(180,360,9):
        color=random.choice([['1c435c','204960'],['132e46','15314a'],['0e1e34','0e233a']][i])
        d.arc((320-r,cy-r,320+r,cy+r),a,a+9,'#'+color,12+i*9)
    for x in (320-r,320+r):
        rect(color,x-9,cy-5,x+9,270)
        for y in range(cy,265,24):
            rect('11253c',x-11,y,x+11,y+4)
        for j in range(12):
            xx=x+R(-15,15); y=R(50,278)
            line(color,xx,y,xx,y+R(8,37),w=R(1,3))
for side in range(2):
    for x in (72,123,164):
        y=R(90,145)
        rect('10243b',x,y,x+28,325)
        rect('19354b',x+27,y,x+29,300)
        for k in range(7):
            yy=y+25*k
            rect('0d1e34',x-3,yy,x+31,yy+4)
            rect('204154',x-3,yy,x+31,yy)
            for a in range(4):
                rect('0c1a30',x+3+a*6,yy+9,x+5+a*6,yy+18)
        for i in range(5):
            line('10243b',x+i*4,y,x+i*4,y-R(8,30),w=3)
    for i in range(8):
        x1=R(0,125); x2=R(174,280); y1=R(-80,30); y2=R(-20,75)
        bend=R(22,120)
        pts=[(x1+(x2-x1)*j/60,y1+(y2-y1)*j/60+bend*math.sin(math.pi*j/60)) for j in range(61)]
        d.line(pts,'#102039',R(1,3))
    im=ImageOps.mirror(im); d=ImageDraw.Draw(im)
haze=Image.new("RGBA",im.size)
h=ImageDraw.Draw(haze)
for i in range(15):
    x=R(238,417); w=R(5,20)
    h.polygon((x,25,x+w,25,x+w-90,239,x-117,239),(123,252,238,R(5,21)))
im.alpha_composite(haze)
for y in range(360):
    haze=Image.new("RGBA",(640,1),(8,15,37,round(75+45*math.sin(y*.009))))
    im.alpha_composite(haze,(0,y))
save('ruins')

# A looping pair of ruined mechanical walls.
start(640,384)
for side in range(2):
    for y in range(0,384,96):
        edge=R(66,86)
        rect('080f21',0,y,edge,y+95)
        for j in range(0,96,12):
            x=edge+R(-6,13)
            rect('0b172a',6,y+j,x,y+j+11)
            rect('1b344a',6,y+j,x-2,y+j+1)
            rect('173048',x-5,y+j+1,x,y+j+9)
            rect('294961',x,y+j+1,x,y+j+6)
            for _ in range(4):
                a=R(3,x); b=R(y+j,y+j+11)
                line('0a1125',a,b,a+R(1,4),b)
        for x in [9,20,37,51]:
            rect('070e1f',x-2,y,x+9,y+95)
            rect('162239',x,y,x+6,y+95)
            rect('2a384c',x+3,y,x+5,y+95)
            rect('495368',x+5,y,x+5,y+95)
            for k in range(0,96,24):
                rect('091127',x-1,y+k,x+7,y+k+4)
                rect('35455c',x-1,y+k,x+7,y+k+1)
        for j in [0,58]:
            a=R(50,68); b=y+j
            poly('070f20',0,b,a-7,b,a,b+7,a,b+26,a-7,b+33,0,b+33)
            poly('26384e',0,b+2,a-8,b+2,a-2,b+8,a-2,b+24,a-9,b+30,0,b+30)
            line('47566a',0,b+2,a-8,b+2,a-2,b+8,a-2,b+23)
            rect('111d32',5,b+6,a-13,b+26)
            rect('0a1226',9,b+8,a-17,b+24)
            for k in range(11,a-21,6):
                line('293344',k,b+10,k+2,b+22,w=3)
                line('424456',k,b+10,k+1,b+15)
            for k in [6,a-9]:
                rect('0a1429',k,b+4,k+2,b+6)
                rect('61737b',k,b+4,k+1,b+4)
        if y%192==0:
            for j in range(6):
                line('d47c3f',3+j*8,y+28,7+j*8,y+24,w=3)
            rect('060f21',56,y+10,73,y+49)
            rect('51283a',59,y+13,70,y+45)
            rect('ff5333',61,y+14,68,y+44)
            rect('ffd16b',63,y+15,67,y+43)
            for b in [14,23,34,43]:
                rect('1a192b',59,y+b,70,y+b+1)
            glow(66,y+28,38,'ff5829',140)
        else:
            for b in [y+16,y+24,y+32]:
                rect('378e9d',67,b,74,b+4)
                rect('affff3',68,b+1,73,b+2)
            glow(72,y+24,27,'41fff6',120)
        for k in range(8):
            x=R(0,60); b=R(y+14,y+60)
            line('0a1223',x,b,x+R(-3,4),b+R(3,27),w=R(1,3))
    im=ImageOps.mirror(im); d=ImageDraw.Draw(im)
save('walls')
start(640,384)
for side in range(2):
    for y in range(0,384,128):
        poly('060b1a',0,y,10,y,10,y+17,28,y+41,28,y+86,10,y+112,10,y+128,0,y+128)
        line('36405a',10,y+18,28,y+42,28,y+85,10,y+111,w=2)
        for j in range(4):
            line('773337',7,y+44+j*10,20,y+48+j*10,w=5)
            line('ff8235',7,y+44+j*10,20,y+48+j*10,w=2)
        glow(14,y+61,24,'ff4925',95)
    im=ImageOps.mirror(im); d=ImageDraw.Draw(im)
save('struts')

# Swept wings with twin engines, glowing canopy and chipped orange panels.
start(67,49)
poly('203456',31,13,20,19,7,24,3,33,23,32,28,40,33,43)
poly('718baa',31,12,23,16,6,24,3,31,26,28,33,39)
poly('d5edf3',28,14,9,23,4,29,25,24)
line('ffffff',8,23,26,14,w=2)
poly('e74b26',22,17,15,20,10,28,18,26)
line('ffb23a',14,21,21,18)
poly('223b5b',5,17,2,23,2,33,5,35,8,33,8,22)
rect('83a4ba',4,19,6,31)
rect('fff8cf',4,19,5,25)
rect('ff762b',3,26,7,29)
poly('203555',16,29,19,13,23,10,28,17,28,38,15,38)
rect('09152c',16,33,27,40)
rect('688aa6',18,35,25,39)
rect('36bdea',18,38,25,40)
rect('dbffff',19,39,24,40)
poly('e75526',17,31,18,16,22,10,25,16,26,32)
poly('ff9d27',18,25,19,15,22,11,22,29)
line('fff1a7',19,17,22,12)
rect('0c2847',19,26,24,32)
for y in [27,29,31]: line('5a80a1',19,y,24,y)
poly('617c9c',24,29,28,11,33,2,33,40,27,35)
poly('dcebf1',26,28,28,13,33,2,33,38)
poly('ff6b22',31,7,33,2,33,11,29,12)
line('ffffff',28,14,33,2)
poly('10263f',27,24,29,15,33,12,33,30,29,29)
poly('188fbf',29,24,30,17,33,14,33,27)
poly('37f9ff',30,22,31,17,33,15,33,21)
line('f3ffff',30,21,32,17)
poly('ff732a',29,32,33,33,33,39)
rect('ffffff',26,29,28,30)
mirror()
outline()
save('wing')
icon=Image.new('RGBA',(72,72)); icon.alpha_composite(im,(3,11))
icon.resize((256,256),0).save('art/wing.ico',sizes=[(16,16),(32,32),(48,48),(64,64),(256,256)])
for f in range(2):
    # Armoured scarab.
    start(35,31)
    for x,y in [(4,9+f*3),(6,20-f*2)]:
        line('27334c',13,15,x,y,x-2,y+5,w=3)
        line('87c755',12,14,x,y,x-2,y+4)
    poly('447438',5,13,9,7,12,6,17,6,17,23,7,21)
    poly('96d336',6,13,11,6,16,7,16,17,7,19)
    line('e7ff7c',6,14,11,7,15,7,w=2)
    poly('476126',12,9,11,3,15,6,17,12)
    line('c1ff40',11,3,14,6,16,11,w=2)
    rect('24333d',10,16,17,22)
    poly('fc5132',10,17,16,19,16,21,11,20)
    rect('fff4a1',12,18,14,19)
    poly('9cdd2c',7,19,11,21,13,25+f,9,23+f)
    line('e9ff81',8,19,10,22,12,25+f)
    mirror(); outline(); save('beetle'+str(f))
    # Floating cyclops, trailing jellyfish tendrils.
    start(31,31)
    for x in [8,13]:
        line('6731aa',x,18,x+2-f*3,23,x-1+f*2,27,w=3)
        line('e798fe',x,18,x+2-f*3,23,x-1+f*2,27)
    poly('8239c2',3,16,5,10,10,5,15,4,15,22,6,21)
    poly('de65fa',4,15,6,10,11,5,15,5,15,20,7,18)
    line('ffd7ff',5,13,8,8,13,6,15,6,w=2)
    rect('992fc9',7,11,9,14)
    mirror()
    ellipse('481e75',8,10,22,23)
    ellipse('fff1d2',9,11,21,21)
    ellipse('1d123d',12,13+f,18,20+f)
    rect('ff63bd',14,16+f,16,18+f)
    rect('ffffff',16,13+f,18,15+f)
    outline(); save('mite'+str(f))
    start(41,33)
    for x,y,a,b in [(11,4,5,8),(6,9,2,15),(6,20,2,24),(12,23,8,29)]:
        shift=f*(2 if y<14 else -3)
        line('481944',17,15,x,y+shift,a,b+shift,w=4)
        line('eb345c',17,14,x,y+shift,a,b+shift,w=2)
        line('ff9d60',x,y+shift,a,b+shift)
    ellipse('932456',11,4,29,20)
    ellipse('fa3858',13,5,27,17)
    line('ffc262',14,11,18,6,20,6,w=2)
    poly('431f46',9,17,15,12,20,12,20,25,13,24)
    poly('ff6748',9,16,15,12,19,12,18,15,12,18)
    rect('ffb429',14,17,18,21)
    rect('fff7cd',15,17,18,19)
    rect('ffec5a',11,19,12,20)
    poly('ffdbc8',14,23,17,23,16,28)
    mirror(); outline(); save('spider'+str(f))
    start(29,25)
    line('ff8235',11,8,7,3,3,2+f*3,w=2)
    poly('a94122',3,15,6,8,12,5,14,5,14,20,6,18)
    poly('ff8a21',4,12,7,8,12,6,14,6,14,14,5,15)
    line('ffed73',5,12,9,8,14,7,w=2)
    rect('4b2242',6,13,14,18)
    rect('ffea5d',8,14,12,16)
    rect('fffedb',9,15,12,16)
    poly('ffcf43',6,17,10,18,11,22,7,20)
    mirror(); outline(); save('centipede'+str(f))
start(21,15)
line('ff7140',2,10,5,6,15,6,18,10,w=2)
ellipse('a5372a',4,2,16,12)
ellipse('fb6c25',5,2,15,10)
line('ffe062',6,6,8,4,12,4,14,6,w=2)
outline(); save('segment')

# Hand-lettered italic arcade marquee.
letters={
'V':['1100011']*5+['1100011','0110110','0111110','0011100'],
'A':['0111110','1111111','1100011','1100011','1111111','1111111','1100011','1100011','1100011'],
'U':['1100011']*7+['1111111','0111110'],
'L':['1100000']*7+['1111111']*2,
'T':['11111111']*2+['00011000']*7,
'W':['110000011']*3+['110010011']*2+['110111011','111111111','111101111','011000110'],
'I':['11']*9,
'N':['1100011','1110011','1111011','1111011','1101111','1101111','1100111','1100011','1100011'],
'G':['0111111','1111111','1100000','1100000','1101111','1100111','1100011','1111111','0111110']}
start(462,68)
x=45
for c in 'VAULT WING':
    if c==' ': x+=11; continue
    for j,row in enumerate(letters[c]):
        for i,k in enumerate(row):
            if k=='0': continue
            for b in range(5):
                y=j*5+b
                u=x+5*i+(45-y)//5
                base= ['ffffff','a5eaff','4ea4d0','dcfffc'] if c in 'VAULT' else ['fff9bf','ffcb38','ff7626','ffab37']
                color=mix(base[0],base[1],y/21) if y<22 else mix(base[2],base[3],(y-22)/23)
                line(color,u,7+y,u+4,7+y)
    x+=5*(1+len(row))
for j in range(3):
    for i in [0,1]:
        a=3+j*9; b=41-j*2
        y=11+11*j
        if i: a,b=461-a,461-b
        poly(['fff6a4','ffbd2e','ff7034'][j],a,y,b,y,b-1,y+7,a+(8 if not i else -8),y+7)
outline(2,'09122c')
top=im
start(462,68)
for shift in range(7,0,-1):
    back=Image.new('RGBA',im.size,'#'+('122341' if shift>4 else '325782'))
    back.putalpha(top.getchannel('A'))
    im.alpha_composite(back,(-shift//3,shift))
im.alpha_composite(top); outline(2,'050c20'); save('logo')

# Nova Rocket, with a violet shell and a bright round window.
start(35,47)
poly('66309f',10,24,3,33,2,43,12,37)
poly('da7bff',10,24,4,33,3,39,10,33)
line('f7cdff',9,26,4,33,3,37)
rect('583477',11,36,17,42)
rect('b676ef',12,40,17,42)
poly('a8b7e7',17,2,10,12,8,19,8,30,11,37,17,37)
poly('f0faff',17,3,12,14,10,22,10,30,13,35,17,35)
poly('a437e0',17,2,10,12,9,16,17,14)
line('fbbaed',11,13,17,3,w=2)
rect('7038a6',10,32,17,34)
mirror()
ellipse('492477',10,16,24,30)
ellipse('9362d7',11,17,23,29)
ellipse('112855',12,18,22,28)
ellipse('12bdeb',13,19,21,26)
rect('cfffff',14,20,17,22)
line('ffffdd',13,43,21,43)
outline()
save('rocket')

for name,color in [('gold','ffac1d'),('blue','24f9ff'),('rose','ff3775'),('purple','c752ff'),('mint','38ff98')]:
    start(81,81)
    glow(40,40,40,color,245)
    save(name)
