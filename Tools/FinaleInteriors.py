"""Pixel scenery for the last evening. Coordinates in the 352 x 192 camera frame."""
import math
from random import Random
from PIL import Image, ImageDraw

# Wood, plaster, china, foliage and dusk colors sampled from the Home and Honeywick sheets.
swatches = """301d22 251c26 4a2722 51384a 75494a 754c60 90625d aa7959 b68962 c49a6c
dcb98a e8cfa6 f3e5c2 fff6d7 ffcf80 f4a959 d99763 a6674f 9b5335 af6776
e8b5ac d99a9a c16b91 844965 426557 4f7659 548750 99ac59 b2cd85 658ca1 8cbfc2
9bd4c3 5c4e92 814329 944f30 9b5335 b87346 45353b ffedbe f9d497""".split()
(dark,night,bean,plum,oak,mauve,terra,cedar,wood,maple,honey,sand,linen,white,sun,
 amber,toast,clay,red,rose,petal,blush,berry,wine,pine,leaf,basil,pea,lime,blue,sky,
 mint,iris,brick,rust,brick2,brick3,ash,butter,peach)=['#'+v for v in swatches]

def paint(folder, record):
    rng=Random(81)
    def canvas(w,h):
        nonlocal im,d
        im=Image.new('RGBA',(w,h))
        d=ImageDraw.Draw(im)
    def save(key):
        path=folder/(key+'.png')
        im.save(path)
        record(path,size=im.size)
    im=d=None
    def box(x,y,r,b,c,edge=None):d.rectangle((x,y,r,b),c,edge)
    def oval(x,y,r,b,c,edge=None):d.ellipse((x,y,r,b),c,edge)
    def line(x,y,r,b,c,w=1):d.line((x,y,r,b),c,w)
    def dot(x,y,c):d.point((x,y),c)
    def tri(p,c):d.polygon(p,c)
    def panel(x,y,r,b,c,rim,glint):
        box(x,y,r,b,c,rim)
        line(x+1,y+1,r-1,y+1,glint)
        line(x+1,y+2,x+1,b-1,glint)
    def bloom(x,y):
        for dx,dy in [(-2,0),(2,0),(0,-2),(0,2)]:
            oval(x+dx-1,y+dy-1,x+dx+1,y+dy+1,white)
        box(x-1,y-1,x+1,y+1,sun)
        dot(x,y,amber)
    def vine(x,y,n,sign=1):
        for j in range(n):
            u=x+int(2*math.sin(j))
            v=y+3*j
            sx=sign*(-1 if j%2==0 else 1)
            line(u,v,x,v+4,pine)
            tri([(u,v+3),(u+sx*5,v+1),(u+sx*4,v-2),(u+sx,v)],pine)
            line(u+sx,v+1,u+sx*4,v-1,pea if j%3 else lime,2)
        if n>=6:bloom(x-3,y+6)
    def kettle(x,y,c):
        oval(x-5,y-7,x+5,y+1,c,dark)
        box(x-4,y-9,x+4,y-7,c,dark)
        line(x-3,y-5,x-3,y-3,peach)
        line(x-3,y+1,x+3,y+1,dark)
    def lantern(x,y):
        line(x,0,x,y,bean)
        for j in range(3,y,4):dot(x,j,toast)
        oval(x-2,y-5,x+2,y-1,None,dark)
        panel(x-5,y,x+5,y+12,amber,dark,sun)
        box(x-3,y+2,x+3,y+10,sun)
        box(x-2,y+4,x+2,y+10,white)
        panel(x-6,y,x+6,y+2,clay,dark,honey)
        panel(x-6,y+11,x+6,y+13,brick,dark,amber)
        box(x-1,y+14,x+1,y+15,oak)
    def stars(x,y,w,h):
        for i in range(w//3):
            u,v=rng.randrange(x,x+w),rng.randrange(y,y+h)
            dot(u,v,white if i%3 else mint)
            if i%13==0:
                line(u-1,v,u+1,v,sun)
                line(u,v-2,u,v+2,white)
    def flowerpot(x,y):
        kettle(x,y,brick3)
        for u in range(-7,8,3):
            oval(x+u-2,y-13,x+u+2,y-8,pine)
            dot(x+u,y-12,lime)
        for u,v in [(-5,-14),(4,-13),(0,-17)]:bloom(x+u,y+v)
    def boards(y0):
        for y in range(y0,192,10):
            box(0,y,352,y+9,rng.choice([cedar,wood,maple]))
            line(0,y,352,y,terra)
            line(0,y+1,352,y+1,maple)
            for x in range(rng.randrange(60),352,64):
                line(x,y,x,y+10,terra)
                dot(x+2,y+4,terra)
                for n in range(7):
                    a=x+rng.randrange(48)
                    b=y+rng.randrange(2,9)
                    line(a,b,a+rng.randrange(2,11),b,rng.choice([wood,maple,cedar]))
    def window(x,y):
        panel(x-4,y-3,x+70,y+44,clay,bean,toast)
        panel(x,y,x+66,y+41,blue,bean,dark)
        box(x+2,y+2,x+65,y+12,iris)
        box(x+2,y+29,x+65,y+40,sky)
        stars(x+3,y+4,59,24)
        oval(x+41,y+7,x+52,y+18,butter)
        oval(x+45,y+6,x+54,y+15,blue)
        for j in range(8):
            a,b=x+2+8*j,y+rng.randrange(29,38)
            tri([(a,b),(a+4,b-6),(a+8,b)],plum)
            box(a,b,a+7,y+40,pine)
            box(a+3,b+1,a+4,b+3,sun)
        for u in [21,43]:panel(x+u,y,x+u+3,y+41,oak,bean,honey)
        box(x,y+20,x+66,y+22,clay,bean)
        for flip in [1,-1]:
            a=x if flip==1 else x+66
            for i,c in [(15,wine),(12,rose),(9,blush),(5,rose),(3,petal)]:
                tri([(a,y),(a+flip*i,y),(a+flip*3,y+26),(a+flip*int(i*.72),y+40),(a,y+40)],c)
            line(a,y+26,a+flip*6,y+25,sun,2)
        panel(x-7,y+41,x+73,y+46,clay,bean,honey)
    def hearth(x,y):
        box(x+8,0,x+48,y+56,brick,bean)
        for j in range(12):
            b=j*6-1
            for i in range(x+9-(j%2)*6,x+48,12):
                a=max(i,x+9)
                box(a,b,min(i+10,x+47),b+4,rng.choice([rust,brick2,brick3]))
        panel(x,y+9,x+56,y+53,brick,bean,toast)
        for j in range(6):
            for i in range(4):
                panel(x+i*14,y+13+j*7,x+i*14+14,y+20+j*7,rng.choice([rust,brick2]),bean,brick3)
        oval(x+10,y+18,x+46,y+51,bean,dark)
        oval(x+12,y+20,x+44,y+51,dark)
        box(x+11,y+33,x+45,y+54,dark)
        for j in range(4):
            oval(x+15+j*7,y+40,x+21+j*7,y+52,rust)
            oval(x+16+j*7,y+43,x+20+j*7,y+49,amber)
        for j in [1,-1]:line(x+28-j*12,y+46,x+28+j*11,y+51,bean,4)
        panel(x-4,y+52,x+60,y+59,oak,dark,toast)
        panel(x-3,y+7,x+59,y+14,oak,dark,toast)
        line(x-1,y+11,x+57,y+11,clay)
        flowerpot(x+10,y+5)
        kettle(x+43,y+5,blue)
        kettle(x+32,y+5,toast)
    def cupboard(x,y,full):
        panel(x,y,x+47,y+46,oak,dark,toast)
        box(x+4,y+4,x+43,y+31,bean)
        for j in [16,31,45]:
            panel(x+2,y+j,x+45,y+j+3,clay,dark,honey)
        panel(x-2,y-1,x+49,y+3,oak,dark,honey)
        for a in [x+3,x+24]:
            panel(a,y+34,a+20,y+46,clay,bean,toast)
            box(a+9,y+38,a+11,y+40,sun,bean)
        if full:
            for i,c in enumerate([white,rose,blue,sun,clay,lime]):kettle(x+10+13*(i%3),y+14+(i//3)*15,c)
        else:
            for i in range(3):line(x+7,y+29-i*2,x+18,y+29-i*2,sand)
            kettle(x+34,y+29,terra)
    def kitchen(full):
        canvas(352,192)
        box(0,0,351,81,sand)
        for j in range(10):
            for i in range(-1,22):
                x=i*17+j%2*8
                box(x,j*8,x+16,j*8+7,rng.choice([sand,sand,honey]),honey)
        boards(77)
        panel(0,67,351,79,clay,bean,toast)
        panel(0,66,351,69,oak,bean,honey)
        for x in [6,76,256,336]:
            panel(x,0,x+10,81,oak,bean,toast)
            line(x+4,2,x+4,79,clay)
            box(x-1,73,x+11,81,oak,bean)
        for x in [82,262]:
            for k in [-1,1]:
                line(x,28,x+25*k,3,bean,8)
                line(x,28,x+25*k,3,clay,5)
        window(133,12)
        hearth(18,25)
        cupboard(271,33,full)
        flowerpot(310,31)
        panel(0,-4,351,8,oak,bean,toast)
        line(0,6,351,6,clay)
        for x in [10,94,226,336]:
            vine(x,6,8)
            vine(x+7,5,4,-1)
        for x,y in [(104,26),(229,26)]:lantern(x,y)
        for x in [6,323]:
            flowerpot(x+10,103)
            flowerpot(x,94)
        # Loom-woven rose rug and its stitched border
        for k,c in [(0,oak),(2,wine),(4,petal),(5,rose),(7,wine),(9,rose)]:
            oval(55+k,84+k,276-k,154-k,c)
        for a in range(0,360,6):
            t=a*math.pi/180
            x=round(165+104*math.cos(t))
            y=round(119+29*math.sin(t))
            box(x-1,y-1,x+1,y+1,petal)
        save('Supper' if not full else 'Evening')
    state=rng.getstate()
    kitchen(False)
    rng.setstate(state)
    kitchen(True)
    canvas(352,192)
    box(0,0,351,191,blue)
    box(0,0,351,35,iris)
    box(0,60,351,85,sky)
    stars(45,3,260,48)
    oval(222,13,242,33,white)
    oval(228,9,244,27,iris)
    for j in range(2):
        for x in range(0,352,17):
            y=rng.randrange(51,65)+j*14
            oval(x-30,y,x+30,y+34,[leaf,pine][j])
    for x in [60,95,199,237,268]:
        y=rng.randrange(61,74)
        box(x,y,x+24,y+18,oak,dark)
        tri([(x-3,y+1),(x+12,y-12),(x+27,y+1)],plum)
        for i in [4,15]:
            panel(x+i,y+5,x+i+5,y+11,sun,bean,white)
    box(0,86,351,121,pine)
    for x in range(45,304,3):
        y=rng.randrange(88,116)
        line(x,y,x+1,y-2,pea)
        if x%4==0:dot(x,y,sun)
    for x in range(41,311,20):
        panel(x,80,x+6,110,oak,bean,maple)
    panel(42,85,310,90,clay,bean,maple)
    boards(109)
    panel(35,117,317,126,oak,bean,honey)
    for x in [0,299]:
        panel(x,0,x+52,131,brick,bean,toast)
        for k in range(4):panel(x+13*k,0,x+13*k+11,128,oak,bean,clay)
        lantern(x+29,46)
        vine(x+38,0,14)
        vine(x+19,0,11)
        flowerpot(x+20,123)
    save('Porch')
    canvas(128,128)
    panel(0,0,127,127,oak,bean,honey)
    for i in range(8):panel(2+i*15,1,17+i*15,125,clay,bean,toast)
    for y in (8,99):
        panel(0,y,127,y+15,oak,bean,maple)
        for k in range(8):oval(7+k*15,y+6,10+k*15,y+9,toast,bean)
    oval(106,62,120,77,amber,bean)
    oval(108,63,115,68,sun)
    save('Shutter')
    canvas(128,64)
    # Carved legs, curved apron, gingham cloth, braided hem and runner
    for x in [12,103]:
        panel(x,32,x+11,57,clay,bean,toast)
        panel(x-2,52,x+13,58,oak,bean,maple)
    for y,c in [(26,bean),(24,clay),(20,wine),(17,rose),(13,petal),(11,white)]:
        oval(1,y,126,y+34,c,bean if y in [26,20,11] else None)
    for x in range(7,123,8):
        y=round(28+15*math.sqrt(1-((x-64)/62)**2))
        oval(x-3,y-1,x+3,y+3,linen)
        dot(x,y+1,rose)
    for x in range(4,125):
        for y in range(12,45):
            if ((x-64)/61)**2+((y-28)/15)**2<1:
                dot(x,y,[white,linen,sand][(x//6)%2+(y//4)%2])
    box(46,12,81,50,rose,wine)
    for x in (48,50,77,79):line(x,13,x,49,petal)
    for x in range(54,77,6):box(x,47,x+2,48,linen)
    save('Feast')
    canvas(32,48)
    for x in [4,24]:
        panel(x,6,x+4,46,clay,bean,honey)
        oval(x-1,4,x+5,10,toast,bean)
    panel(5,8,27,20,clay,bean,honey)
    oval(13,12,19,17,amber,bean)
    panel(2,28,29,36,clay,bean,toast)
    panel(1,24,30,31,wine,bean,rose)
    line(4,26,27,26,petal)
    save('Seat')
    canvas(48,16)
    for i in (6,38):
        panel(i,2,i+4,12,clay,bean,toast)
        box(i-2,10,i+6,12,oak,bean)
    save('Stand')
    canvas(48,32)
    panel(1,3,46,29,clay,dark,honey)
    box(3,5,44,27,linen,bean)
    save('Frame')
    canvas(32,16)
    oval(1,3,30,12,bean)
    save('Shade')
    canvas(352,32)
    for i in range(2):
        for x in range(176):
            y=int(1+12*math.sin(math.pi*x/176))
            dot(i*176+x,y,bean)
            if x%16==8:
                u=i*176+x
                tri([(u-6,y),(u+6,y),(u,y+11)],[rose,blue,amber,leaf][(x//16+i)%4])
                box(u-1,y+3,u+1,y+5,butter)
            if x%16==0:oval(i*176+x-1,y,i*176+x+1,y+3,white)
    save('Streamers')
    canvas(352,192)
    for y in range(192):
        for x in range(352):
            r=((x-176)/190)**2+((y-82)/111)**2
            dot(x,y,(48,29,34,8*min(22,max(0,round(12*r-2)))))
    save('Patina')
