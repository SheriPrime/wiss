"""Draw the baking bench in reference pixels. Run AuthorHearth.Import in Unity afterwards."""
import json, math
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[1]/"Assets/_Project/Art/Sprites/Hearth"
root.mkdir(parents=True, exist_ok=True)
rng=Random(35)
ink,oak,walnut,toast,amber,gold,light,linen,white,rose,red,wine,sea,mint,green,leaf,pea,slate,iron = [
    '#'+c for c in '35202c 613236 8f4937 bf6c42 e79a54 f6c46f ffe5a4 ffefd2 fffbe6 e27870 b74849 752f43 418586 9ad7bc 31574a 628353 acc569 56506a 30293c'.split()]
sprites={}
def canvas(name,w,h):
    global img,d
    img=Image.new('RGBA',(w,h))
    sprites[name]=img
    d=ImageDraw.Draw(img)
def box(x,y,r,b,c,edge=None):d.rectangle((x,y,r,b),c,edge)
def line(x,y,r,b,c,w=1):d.line((x,y,r,b),c,w)
def dot(x,y,c):d.point((x,y),c)
def oval(x,y,r,b,c,edge=None):d.ellipse((x,y,r,b),c,edge)
def poly(pts,c,edge=None):d.polygon(pts,c,edge)
def roundbox(x,y,r,b,rad,c,edge=None):d.rounded_rectangle((x,y,r,b),rad,c,edge)
def bevel(x,y,r,b,face,top=amber,edge=ink):
    box(x,y,r,b,face,edge)
    line(x+1,y+1,r-1,y+1,top)
    line(x+1,y+1,x+1,b-1,top)
    line(x+2,b-1,r-1,b-1,oak)
def board(x,y,r,b,face):
    bevel(x,y,r,b,face)
    for j in range(max(1,(r-x)*(b-y)//78)):
        u,v=rng.randint(x+2,r-3),rng.randint(y+2,b-2)
        line(u,v,min(r-2,u+rng.randint(1,15)),v,rng.choice([walnut,toast,amber]))
def heart(x,y,c):
    poly([(x-3,y-2),(x-2,y-3),(x,y-1),(x+2,y-3),(x+3,y-2),(x+3,y),(x,y+3),(x-3,y)],c)
def leafspray(x,y,n):
    for i in range(n):
        a=rng.random()*6.28
        u,v=x+int(math.cos(a)*rng.randint(5,15)),y+int(math.sin(a)*rng.randint(3,13))
        line(x,y+4,u,v,green,2)
        oval(u-4,v-3,u+3,v+2,green)
        line(u-3,v-2,u+1,v-2,pea if i%2 else leaf,2)
def vine(x,y,h):
    for v in range(y,y+h,4):
        u=x+round(3*math.sin(v*.16))
        line(u,v,u+1,v+5,green)
        s=1 if v%8 else -1
        poly([(u,v),(u+s*7,v-2),(u+s*5,v+3),(u,v+4)],green)
        line(u+s*2,v,u+s*6,v-1,pea if v%3 else leaf,2)
        if v%24==0:
            oval(u-3,v-1,u+1,v+3,linen)
            dot(u-1,v+1,amber)
def pot(x,y,c):
    poly([(x-11,y-18),(x+11,y-18),(x+8,y),(x-8,y)],c,ink)
    bevel(x-12,y-20,x+12,y-15,c,gold)
    line(x-7,y-13,x-6,y-4,amber,2)
    leafspray(x,y-24,19)
def jar(x,y,h,c):
    roundbox(x-10,y-h+4,x+10,y,5,c,ink)
    line(x-7,y-h+9,x-7,y-5,light,2)
    bevel(x-8,y-h,x+8,y-h+5,walnut)
    box(x-4,y-13,x+6,y-6,linen)
    heart(x+1,y-9,red)
def kitchen(night):
    canvas('night' if night else 'day',480,270)
    box(0,0,479,269,'#be7c54')
    for y in range(0,135,16):
        for x in range(-30 if y%32 else 0,480,32):
            c=rng.choice(['#e5ae72','#edbd82','#e7b17a','#eab379'])
            box(x,y,x+30,y+14,c)
            line(x+1,y+1,x+28,y+1,'#f6ce89')
            if rng.random()<.24:line(x+5,y+10,x+11,y+10,'#d89a68')
    for u in (3,116,289,464):
        bevel(u-5,0,u+6,140,walnut)
        line(u+4,0,u+4,136,toast)
    # Garden window, curtain folds, hills and rooftops.
    bevel(14,8,111,102,toast)
    bevel(18,12,107,98,walnut)
    box(21,16,104,94,'#45447e' if night else '#7ebec6')
    box(21,46,104,94,'#68609b' if night else '#afe2d0')
    box(21,61,104,94,'#b484a2' if night else '#ffdc96')
    oval(73,25,89,41,light if night else '#fff4bc')
    if night:
        oval(78,22,92,36,'#45447e')
        for j in range(29):dot(rng.randint(24,101),rng.randint(17,57),light)
    else:
        for x,y in [(43,34),(84,52)]:
            for a,b in [(0,0),(-6,3),(6,2)]:
                oval(x+a-6,y+b-4,x+a+6,y+b+4,linen)
            line(x-15,y+6,x+14,y+6,linen,2)
    for k in range(2):
        for x in range(21,105):
            y=round(64+k*10+6*math.sin(x*.079+2*k))
            line(x,y,x,96,(['#565178','#443958'] if night else ['#73a27a','#487869'])[k])
    for x,y in [(35,75),(66,69),(86,81)]:
        box(x-6,y,x+6,95,oak if night else gold)
        poly([(x-9,y+1),(x,y-7),(x+9,y+1)],wine if night else red)
        box(x-3,y+4,x-1,y+7,gold if night else oak)
        box(x+2,y+4,x+4,y+7,gold if night else oak)
    for x in (47,78):bevel(x,14,x+3,96,walnut)
    bevel(19,54,106,58,walnut)
    for x,s in [(14,1),(111,-1)]:
        for i,c in enumerate((wine,red,rose)):
            a=x+s*i*3
            poly([(a,11),(a+s*(26-i*5),11),(a+s*(20-i*5),37),(a+s*(12-i*4),62),(a+s*(15-i*4),93),(a,89)],c,oak)
        box(min(x,x+s*14),59,max(x,x+s*14),63,gold,oak)
    board(9,95,117,102,toast)
    pot(38,95,red)
    for x in (8,116):vine(x,0,37)
    # Beam, hanging copper utensils and the suspended recipe sign.
    board(117,-4,300,9,walnut)
    for x,h in [(126,44),(139,50),(278,46),(291,36)]:
        box(x-1,11,x+1,h,oak,ink)
        oval(x-3,10,x+3,16,None,ink)
        oval(x-6,h-2,x+6,h+12,toast,ink)
        oval(x-4,h,x+5,h+8,walnut,amber)
        line(x-3,h+2,x-3,h+4,light)
    for x in (172,247):line(x,4,x,24,ink,2)
    jar(284,120,26,sea)
    # Masonry around a rebated arch and glowing firebox.
    box(298,0,464,145,oak,ink)
    for y in range(0,140,12):
        for x in range(298-(14 if y%24 else 0),463,28):
            u,r=max(299,x),min(463,x+26)
            roundbox(u,y,r,y+10,2,rng.choice(['#af5340','#b96142','#a9503c','#bf6845']))
            line(u+2,y+1,r-2,y+1,'#d97d4a')
            line(u+1,y+9,r-2,y+9,'#85393a')
    for radius,c in [(61,ink),(59,toast),(55,oak),(47,ink),(44,'#6d2a2d'),(40,'#4e2229')]:
        x,y=381,91
        d.pieslice((x-radius,y-radius,x+radius,y+radius),180,360,c)
        box(x-radius,y,x+radius,106,c)
    for j in range(15):
        a=j*math.pi/14
        line(381+round(48*math.cos(a)),91-round(48*math.sin(a)),381+round(59*math.cos(a)),91-round(59*math.sin(a)),ink,2)
    for x in (325,429):bevel(x,90,x+9,106,toast)
    for y in (76,85,94):line(345,y,417,y,'#6a2b2a')
    bevel(315,102,448,109,slate,'#a68375')
    bevel(325,110,438,141,iron,slate)
    box(333,113,430,138,'#74292a',ink)
    for x in (329,434):dot(x,117,gold)
    board(296,17,466,26,walnut)
    for x in [333,353,409,429]:jar(x,17,26,sea if x<380 else wine)
    for x in (299,461):vine(x,0,61)
    bevel(372,24,390,41,walnut)
    heart(381,33,gold)
    # The oak worktop and hand-stitched gingham cloth.
    for y in range(130,271,18):
        board(-3,y,483,y+18,rng.choice(['#cb8251','#cc8351','#d28a53']))
    for x in [13,456]:
        for v in range(134,240):
            u=x+int((v-130)*.09)
            for q in range(14):
                dot(u+q,v,[linen,rose,rose,red][(q//4%2)+2*(v//4%2)])
    box(0,238,479,269,ink)
    line(0,238,479,238,gold)
    line(0,240,479,240,walnut)
    # A folded towel and pin by the bowl.
    for y in range(138,167):
        for x in range(46,123):
            dot(x,y,[linen,'#f2bd98','#f2bd98','#ce7863'][((x//6)%2)+2*((y//5)%2)])
    for x in (39,111):roundbox(x,149,x+20,155,3,walnut,ink)
    roundbox(53,144,116,160,4,amber,ink)
    line(57,146,110,146,light,2)
    line(56,157,112,157,toast,2)
    for x in (56,109):line(x,146,x,159,walnut)
    for x in (19,43,68,86):jar(x,133,23+x%11,sea if x%2 else red)
    for x in [292,309,330,412,425]:
        for j in range(9):
            dot(x+rng.randint(-6,6),147+rng.randint(-5,7),linen)
    pot(449,145,sea)
    for x in (370,385,398):
        oval(x-9,145,x+9,155,linen,oak)
        oval(x-6,147,x+6,152,'#f4d1a3')
        oval(x-4,136,x+4,147,white,oak)
for night in (False,True):kitchen(night)

canvas("pixel",4,4)
box(0,0,3,3,'#ffffff')
canvas("sign",144,33)
roundbox(0,1,143,32,6,ink)
roundbox(1,0,142,30,5,toast,ink)
roundbox(3,2,140,28,4,oak,gold)
roundbox(5,4,138,26,3,'#592935',walnut)
for x in (14,129):
    heart(x,15,gold)
    dot(x-2,13,white)
canvas("star",9,9)
poly([(4,0),(5,3),(8,4),(5,5),(4,8),(3,5),(0,4),(3,3)],gold)
box(3,3,5,5,white)
canvas("arrow",13,9)
poly([(0,0),(12,0),(6,8)],gold,oak)
line(2,1,10,1,white)
canvas("check",15,15)
oval(0,0,14,14,green,ink)
line(3,7,6,10,light,2)
line(6,10,11,4,light,2)
canvas("shadow",80,12)
oval(0,0,79,11,'#4f223a79')
canvas("ember",100,28)
for i in range(13):oval(4*i, i,99-i*4,27-i,(255,115,30,8+6*i))
for n in range(3):
    canvas("fire"+str(n),98,21)
    for x in range(3,95,6):
        h=rng.randint(5,19)
        poly([(x-5,20),(x-3,20-h//2),(x+3,20-h),(x+3,17),(x+7,20)],'#f25726')
        oval(x-3,20-h//2,x+4,21,amber)
        oval(x-2,19-h//4,x+2,21,light)
    for x in range(0,98,10):box(x,8,x+2,20,iron,ink)
    box(0,18,97,20,slate,ink)

# Open recipe book on a slanted wooden stand.
canvas("book",78,64)
for x in (9,61):bevel(x,47,x+6,62,walnut)
roundbox(0,6,77,54,3,red,ink)
for x in (3,39):
    roundbox(x,3,x+35,51,3,amber,oak)
    roundbox(x,1,x+35,48,3,light,walnut)
    roundbox(x+2,0,x+33,45,2,linen,amber)
line(38,4,38,50,toast)
line(39,4,39,50,gold)
for x in (10,46):line(x,7,x+22,7,toast)
heart(21,7,red)
for j in range(5):
    y=13+6*j
    box(10,y,14,y+4,light,toast)
    line(18,y+2,27+j%3*2,y+2,toast)
    line(18,y+3,23,y+3,gold)
line(47,38,66,38,amber)
line(50,41,63,41,amber)
bevel(1,53,76,58,toast)
poly([(30,45),(35,45),(35,63),(32,60),(30,63)],red,wine)
canvas("tick",7,7)
line(0,2,2,5,green,2)
line(2,5,6,0,green,2)
for sel in [0,1]:
    canvas("plate"+str(sel),68,22)
    oval(0,0,67,21,amber if sel else sea,ink)
    oval(1,0,66,18,gold if sel else linen,oak)
    oval(4,1,63,16,white)
    oval(8,3,59,15,light if sel else '#f2c995',amber)
    canvas("tag"+str(sel),80,20)
    roundbox(0,0,79,19,4,ink)
    roundbox(1,0,78,17,3,gold if sel else oak,light if sel else toast)
    for x in (5,74):box(x,8,x+1,9,walnut if sel else amber)
canvas('egg',40,38)
oval(7,3,32,36,'#cf7954',ink)
oval(8,4,30,33,'#ffbf87')
oval(11,7,18,14,linen)
for x,y in [(24,17),(18,29),(13,26),(19,22),(22,25)]:box(x,y,x+1,y+1,toast)
canvas('milk',40,38)
roundbox(8,11,31,36,5,mint,ink)
box(13,4,26,15,mint,ink)
roundbox(10,12,29,34,4,white)
box(15,8,24,14,white)
roundbox(11,1,28,6,2,red,ink)
line(13,2,26,2,rose)
box(9,18,30,29,sea,green)
heart(20,23,white)
canvas('wheat',40,38)
for i in range(5):
    x,y=5+i*7,2+abs(i-2)*4
    line(x,y+4,24-i*2,36,oak,3)
    line(x,y+3,24-i*2,35,amber)
    for j in range(3):
        u=x+(20-x)*j//5
        for s in [-1,1]:
            v=y+5*j
            poly([(u,v+8),(u+s*4,v+4),(u+s*4,v),(u,v+2)],gold,walnut)
            dot(u+s*2,v+3,white)
roundbox(11,25,28,29,2,red,oak)
line(13,26,25,26,rose)
canvas("sugar",40,38)
for x,y in [(13,14),(3,22),(22,22),(12,20),(13,7)]:
    box(x,y,x+13,y+13,'#d5bbca',oak)
    box(x+1,y+1,x+10,y+10,white)
    line(x+2,y+9,x+8,y+9,linen)
    dot(x+3,y+4,'#e5cdb3')
    dot(x+6,y+7,'#e5cdb3')
canvas("chocolate",40,38)
box(6,1,33,34,oak,ink)
for x in (8,16,24):
    for y in (3,12,21):bevel(x,y,x+7,y+8,walnut,toast)
poly([(6,14),(33,22),(33,36),(5,36)],red,ink)
line(6,15,32,22,linen,3)
heart(18,27,light)
canvas("pod",40,38)
for i,c in enumerate([toast,amber,gold]):
    oval(6+i*4,4,33-i*4,35,c,oak)
line(20,6,20,33,toast)
oval(19,1,32,7,leaf,green)


canvas("bowl",102,54)
oval(1,0,100,32,linen,ink)
oval(5,3,96,30,'#b47960',sea)
oval(10,9,91,29,'#d8956e')
canvas("lip",102,54)
poly([(2,16),(99,16),(86,42),(72,51),(29,51),(15,42)],sea,ink)
box(29,49,72,53,green,ink)
poly([(9,21),(91,21),(82,39),(71,46),(32,46),(20,38)],mint)
oval(1,1,100,31,linen,ink)
oval(0,-1,101,27,(0,0,0,0))
line(24,34,77,34,sea)
oval(41,27,60,46,sea,green)
heart(51,37,light)
for x in (28,34,67,73):oval(x,37,x+2,39,white)
for name,c in [('milkPool',white),('batter',oak),('dough',walnut)]:
    canvas(name,86,20)
    oval(0,0,85,19,c)
    for i in range(10):dot(rng.randint(14,71),rng.randint(6,14),linen if name=='milkPool' else toast)
for i in range(4):
    canvas("swirl"+str(i),86,20)
    for j in range(4):
        a=90*i+70*j
        d.arc((4+j*4,j,81-j*4,19-j),a,a+135,toast if j%2 else ink,2)
canvas("yolk",36,19)
oval(0,4,35,18,white,amber)
oval(9,0,26,15,amber,walnut)
oval(10,1,25,12,gold)
box(13,3,16,5,white)
for i,c in enumerate([linen,white,oak]):
    canvas("pile"+str(i),32,15)
    for _ in range(35):
        x=rng.randrange(27)
        y=rng.randrange(abs(13-x)//2,10)
        box(x,y,x+4,y+4,c,[amber,'#efd3c6',ink][i])
        line(x+1,y+1,x+3,y+1,toast if i==2 else white)
canvas("spoon",14,54)
roundbox(4,0,9,45,2,amber,ink)
line(5,3,5,38,gold)
oval(0,35,13,53,toast,ink)
oval(3,38,10,51,walnut)
canvas('pan',86,30)
roundbox(1,6,84,28,8,iron,ink)
roundbox(3,6,81,25,7,slate)
box(12,12,17,24,'#968698')
oval(0,0,85,16,slate,ink)
oval(3,2,82,14,oak,iron)
d.arc((6,4,79,11),180,345,toast,2)
canvas("empty",86,30)
img.paste(sprites['pan'])
oval(3,2,82,14,iron,ink)
canvas("pouring",68,50)
poly([(0,16),(67,16),(51,41),(39,47),(18,43),(9,30)],sea,ink)
poly([(5,14),(62,16),(48,37),(38,43),(20,39)],mint)
oval(0,0,67,23,linen,ink)
oval(3,2,64,20,oak,sea)
heart(31,32,sea)
canvas("stream",12,30)
box(1,1,10,29,oak)
line(3,1,3,27,walnut,2)
oval(0,24,11,29,oak)
canvas('sponge',80,32)
roundbox(1,3,78,31,10,oak,ink)
oval(2,0,77,21,walnut,ink)
for _ in range(55):
    x,y=rng.randint(9,70),rng.randint(5,20)
    line(x,y,x+1,y,rng.choice([oak,toast]))
canvas('cake',96,64)
oval(0,41,95,63,sea,ink)
oval(1,39,94,60,linen,walnut)
oval(7,42,88,58,light,amber)
roundbox(8,17,87,55,10,oak,ink)
roundbox(9,18,86,51,9,walnut)
roundbox(9,21,86,42,9,'#fcada5',ink)
roundbox(9,18,86,38,9,oak,ink)
for x in range(12,86,9):
    y=28+rng.randint(-3,6)
    roundbox(x-3,16,x+4,y,3,'#ffc1b6',ink)
    roundbox(x-2,16,x+3,y-3,2,white)
oval(8,8,87,27,white,ink)
oval(14,10,81,24,'#ffe2ce')
for x,y in [(22,13),(38,10),(56,10),(72,13),(32,20),(48,21),(64,20)]:
    oval(x-6,y-9,x+6,y+2,rose,wine)
    oval(x-5,y-8,x+5,y,red)
    box(x-3,y-6,x-1,y-4,linen)
    dot(x+2,y-3,gold)
    poly([(x-5,y-10),(x,y-8),(x+4,y-10),(x+2,y-6)],leaf,green)
canvas('rose',26,24)
for x,y in [(7,16),(17,16),(13,14),(8,11),(16,10),(12,7)]:
    oval(x-6,y-6,x+6,y+5,'#ffb3ab',wine)
    oval(x-5,y-5,x+5,y+2,white)
poly([(8,6),(16,0),(16,8)],white)
canvas('bag',28,55)
poly([(10,52),(17,52),(19,39),(8,39)],slate,ink)
poly([(0,0),(27,0),(20,15),(7,15)],rose,wine)
poly([(12,49),(0,22),(7,10),(20,10),(27,22),(16,49)],'#ffb3ab',wine)
poly([(12,46),(2,21),(9,12),(14,12)],white)
box(6,8,21,12,red,wine)
heart(14,24,red)
canvas("paper",276,52)
roundbox(0,0,275,51,7,slate,ink)
roundbox(4,3,271,47,5,linen,iron)
for i in range(6):
    x=33+i*42
    for a in range(0,360,30):d.arc((x-14,11,x+14,39),a,a+14,toast,2)

# Pack reference-pixel rects. Layout coordinates start at the top left.
sheet=Image.new('RGBA',(1024,1024))
x=y=2
row=0
parts=[]
for name,s in sprites.items():
    w,h=s.size
    if x+w+2>sheet.width:
        x,y,row=2,y+row+4,0
    assert y+h+2<=sheet.height
    sheet.paste(s,(x,y))
    parts.append(dict(name=name,x=x,y=y,w=w,h=h))
    x+=w+4
    row=max(row,h)
sheet.crop((0,0,1024,2**(y+row+1).bit_length())).save(root/'Hearth.png')
(root/'HearthLayout.json').write_text(json.dumps(dict(parts=parts),indent=2)+'\n')

