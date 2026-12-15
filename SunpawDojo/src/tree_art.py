"""Campaign panorama. A vertical slice of the tree scrolls over a distant sky."""
from PIL import Image, ImageDraw, ImageFilter
from math import sin, cos, pi
import random
import numpy as np
import art as a
from art import OUT, save_art, ink, line, oval, poly, rect, mix

rng = random.Random(127)
LEVELS = 15
STEP = 96
TOP = 240


def sky():
    a.canvas((640, 360), scale=2)
    for i in range(360):
        rect(0,i,640,1,mix('182152','579ac1',i/210) if i<210 else mix('579ac1','ffbc8f',(i-210)/150))
    for _ in range(235):
        x,y=rng.randrange(640),rng.randrange(225)
        w=rng.choice([.5,.5,.75,1])
        oval(x,y,w,w,'bbdcf6')
        if w==1:
            line('9fc7ee',1,x,y-2,x,y+2)
            line('9fc7ee',1,x-2,y,x+2,y)
    oval(175,99,48,48,'c9e8fd')
    oval(175,99,46,46,'d6e0d8')
    for j in range(30):
        x,y=rng.randrange(640),rng.randrange(75,253)
        col=mix('777cc1','f6b6ac',y/260)
        w=rng.randrange(20,73)
        for k in range(8):
            oval(x+rng.randrange(-w,w),y,rng.randint(9,24),rng.randint(1,4),col)
        line('ffdbc5',1,x-w,y+3,x+w+10,y+3)
    for i,col in enumerate(('53639d','3b4e83','2b3b69','22284a')):
        for x in range(-60,704,46):
            y=int(202+40*i+26*sin(x*.02+i)+rng.randrange(-28,17))
            poly(col,x-81,y+110,x-47,y+35,x-23,y+23,x-7,y+3,x,y,x+10,y+10,
                 x+17,y+40,x+32,y+51,x+64,y+108,x+77,370,x-81,370)
            if i>=1:
                for k in range(7):
                    u=x+rng.randint(-22,22)
                    v=y+abs(x-u)+6
                    poly(col,u-5,v,u,v-rng.randrange(12,25),u+5,v)
    for x,y,s in [(26,272,9),(568,280,8),(455,292,5)]:
        a.pagoda(x,y,s,'283058','ffd298')
    scene=np.array(a.im.convert('RGB'),dtype=np.float32)
    y,x=np.mgrid[:720,:1280].astype(np.float32)/2
    scene+=np.exp(-((x-175)**2+(y-99)**2)/(76**2))[...,None]*[35,42,23]
    scene*= (1-.32*((x-320)/320)**4)[...,None]
    save_art(Image.fromarray(np.uint8(np.clip(scene,0,255))),'treeSky.png')


def leaves(x,y,width,height):
    # Deep blue shadows and sunlit edges form clusters of cherry blossoms.
    for i in range(42):
        angle=rng.random()*2*pi
        r=rng.random()**.5
        u=x+cos(angle)*width*r
        v=y+sin(angle)*height*r
        w=rng.randint(4,11)
        col=rng.choice(['57244c','822453','ad315c','de4c6a'])
        oval(u,v,w,w*.59,col)
        for j in range(8):
            b=u+rng.uniform(-w,w)
            c=v+rng.uniform(-w*.8,1)
            oval(b,c,rng.uniform(1,3),rng.uniform(.8,2),rng.choice([col,'f57788','f4a3a0','e85570']))


def trunk_x(y):
    return 320+12*sin(y/54)+6*cos(y/28)


def trunk(height):
    # Texture follows the grain around the bends of the trunk.
    ys=list(range(TOP-102,height+12,4))
    def path(offset):
        return [(trunk_x(y)+offset*(.78+y/height*.3)+3*sin(y/21+offset*.12),y) for y in ys]
    a.d.polygon([(x*2,y*2) for x,y in path(-45)+path(45)[::-1]],'#231a35')
    for i in range(-41,42,3):
        col=rng.choice(['321d36','40233b','612f43','783a47','51253a'])
        if abs(i)>37: col='a95250'
        a.d.line([(x*2,y*2) for x,y in path(i)],'#'+col,width=7)
    for _ in range(160):
        y=rng.randrange(TOP,height)
        x=trunk_x(y)+rng.randint(-29,29)
        line('2f1933',1,x,y,x-2,y+7,x,y+13,x+1,y+23)


def lantern(x,y):
    line('ebad57',1,x,y-8,x,y+13)
    rect(x-1,y+10,3,6,'e74639')
    oval(x,y,6,8,ink)
    oval(x,y,5,7,'fa4631')
    oval(x,y,3,6,'ffa32f')
    oval(x,y,2,4,'fff28c')
    for j in (-1,1):
        rect(x-4,y+j*7-1,9,3,ink)
        rect(x-3,y+j*7,7,1,'ffaf39')


def roof(x,y,w,h,body,edge,style):
    # Upturned eaves, overlapping tile rows and gilt ridge caps.
    tip=[6,2,9,5,1][style]
    span=[.22,.53,.04,.32,.12][style]*w
    poly(ink,x-w-2,y-tip-2,x-w*.61,y-5,x-span,y-h-2,x+span,y-h-2,
         x+w*.61,y-5,x+w+2,y-tip-2,x+w-5,y+5,x-w+5,y+5)
    poly(body,x-w,y-tip,x-w*.57,y-4,x-span,y-h,x+span,y-h,x+w*.57,y-4,x+w,y-tip,
         x+w-6,y+1,x-w+6,y+1)
    for j in range(-6,7):
        line(edge,1,x+span*j/7,y-h,x+w*.55*j/7,y-4,x+w*.86*j/7,y)
    line(edge,2,x-w,y-tip,x-w+7,y,x+w-7,y,x+w,y-tip)
    line('ffc467',1,x-w+7,y+2,x+w-7,y+2)
    line('ffc467',2,x-span-2,y-h,x+span+2,y-h)
    for u in (-1,1):
        oval(x+u*w,y-tip-1,1.5,2,'ffd574')


def house(x,y,index):
    # Five roof profiles, three floor plans and fifteen roof / timber combinations.
    theme=index%5
    tier=index//5
    body,edge=[('087689','55e7ce'),('a22e48','ff7761'),('584597','bd98ff'),
               ('296d48','9bd957'),('ac5124','ffb93d')][theme]
    wood=['a33b2c','47325f','973e42','cc7922'][tier]
    if index==LEVELS: body,edge='ac5414','ffdc53'
    w=[31,36,29,39][tier]
    h=32+(theme%2)*4
    rect(x-w-5,y-6,2*w+11,6,ink)
    rect(x-w-2,y-9,2*w+5,4,'dc8650')
    rect(x-w,y-h,2*w+1,h-8,wood)
    for side in (-1,1):
        u=x+side*(w-10)
        rect(u-7,y-h+5,15,h-16,ink)
        rect(u-5,y-h+6,11,h-19,'ff9842')
        rect(u-5,y-h+8,11,7,'ffe79c')
        line(wood,1,u,y-h+5,u,y-11)
        line(wood,1,u-6,y-19,u+6,y-19)
        rect(x+side*w-2,y-h+1,5,h-8,ink)
        rect(x+side*w-1,y-h+1,2,h-8,'e67843')
    rect(x-10,y-h+3,21,h-9,ink)
    rect(x-8,y-h+4,17,h-12,body)
    line(ink,1,x,y-h+3,x,y-8)
    oval(x,y-18,3,3,'ffcb55')
    for j in range(3):
        rect(x-11-2*j,y-7+j*2,23+j*4,2,['f1b265','ae5c43','f1b265'][j])
    if tier in (1,3):
        rect(x-17,y-h-23,35,18,ink)
        for dx in (-10,0,10): rect(x+dx-3,y-h-21,7,12,'ffca57')
        roof(x,y-h-23,29,11,body,edge,theme)
    if tier==2:
        for side in (-1,1):
            u=x+side*35
            rect(u-9,y-24,18,24,ink)
            rect(u-6,y-21,12,17,wood)
            rect(u-3,y-17,6,9,'ffd962')
            roof(u,y-24,15,7,body,edge,2)
    roof(x,y-h,w+12,14 if tier==1 else 19,body,edge,theme)
    oval(x,y-h-6,5,5,ink)
    oval(x,y-h-6,3,3,'ffc345')
    for side in (-1,1):
        lantern(x+side*(w+6),y-h+13)
    peak=y-h-(34 if tier in (1,3) else 19)
    line(ink,2,x,peak,x,peak-10)
    oval(x,peak-8,2,3,'ffdf7b')
    if tier==2:
        for u in (-1,1):
            poly(body,x,peak-7,x+u*19,peak-8,x+u*14,peak-5,x+u*17,peak-2,x,peak-1)


def branch(y,index):
    side=1 if index%2==0 else -1
    root=trunk_x(y+35)
    def x(distance): return 320+side*distance
    for color,width,dy in [(ink,32,8),('50233b',26,5),('8a4147',14,1),('cc6350',4,0)]:
        line(color,width,root,y+67+dy,x(57),y+27+dy,x(118),y+15+dy,x(222),y+9+dy,x(268),y+1+dy)
    for _ in range(10):
        u=rng.randrange(60,230)
        v=y+int(35-u*.085)+rng.randrange(6)
        line('341831',2,x(u),v,x(u+14),v-4,x(u+30),v-5)
    # Blend each limb into the bark along its curve.
    for j in range(8):
        u=root+side*(j*2-6)
        line(['50233b','69313f','412034'][j%3],3,u,y+58+j*2,u-side*4,y+81,u-side*5,y+91+j*2)
    for u in (50,252):
        leaves(x(u),y+17,28,9)
    line(ink,5,x(237),y+10,x(284),y-6,x(303),y-33)
    leaves(x(296),y-32,21,16)
    if index%3!=1: lantern(x(234),y+32)
    for u in (90,192):
        for j in range(4):
            line('d8934a',2,x(u+3*j),y+6,x(u+3*j+6),y+26-j)
    # A level floor makes the landing point clear even against the bark.
    u=min(x(39),x(280))
    rect(u,y-1,241,12,ink)
    rect(u+2,y+1,237,6,'863944')
    for i in range(12):
        rect(u+4+19*i,y+2,17,4,'b05543')
    rect(u,y-1,241,3,'ffc474')
    house(x(229),y,index)


def generate():
    sky()
    bottom=TOP+STEP*LEVELS
    a.canvas((640,bottom+110),scale=2)
    for i in range(LEVELS+1):
        y=bottom-i*STEP
        side=1 if i%2==0 else -1
        line('321937',12,trunk_x(y+30),y+30,320+side*65,y-4,320+side*126,y-52)
        line('462243',6,320+side*55,y+4,320+side*128,y-53,320+side*207,y-67)
        for j in range(4):
            leaves(320+side*(116+j*35),y-47-j*6,38,12)
    trunk(bottom+110)
    for i in range(LEVELS+1):
        branch(bottom-i*STEP,i)
    for side in (-1,1):
        for thickness,color,offset in [(18,'231a35',0),(13,'6d3344',-3),(4,'a14c4d',-5)]:
            line(color,thickness,320,TOP-65+offset,320+side*66,TOP-93+offset,320+side*140,TOP-81+offset)
    for x in range(133,520,27):
        leaves(x,TOP-112+int((x-320)**2/770),40,25)
    save_art(a.im,'tree.png')
    # The waiting animals use small atlas cells so a camera pan never evicts
    # either duelist from the full-size animation cache.
    atlas=Image.new('RGBA',(5*192,16*152))
    for kind in range(16):
        with Image.open(OUT/f'animal{kind}.png') as sheet:
            for j,pose in enumerate([0,1,2,3,15]):
                frame=sheet.crop((pose*384,0,pose*384+384,304))
                atlas.paste(frame.resize((192,152),Image.Resampling.LANCZOS),(192*j,152*kind))
    save_art(atlas,'waiting.png')


if __name__=='__main__':
    generate()
