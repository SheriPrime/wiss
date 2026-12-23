"""Run from repository root with Pillow, numpy and ffmpeg."""
import hashlib,json,subprocess
from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np
root=Path('Assets/_Project')
art=root/'Art/Sprites/BirthdayFinale'
audio=root/'Audio/BirthdayFinale'
palette='4A2F27 F2C14E 8DB580 E56B7F FFF8EE F9E3B4 C99A2E 7A5A4E FFF3C4 FFF3A0 5FD0BC 8A4A2E'.split()
ink,butter,green,pink,cream,pale,gold,brown,moon,light,teal,cocoa=['#'+p for p in palette]
manifest={}
def record(path,**data):
    manifest[path.stem]=dict(path=str(path),sha=hashlib.sha256(path.read_bytes()).hexdigest(),**data)
def canvas(w=16,h=16):
    global im,d
    im=Image.new('RGBA',(w,h))
    d=ImageDraw.Draw(im)
def rect(x,y,X,Y,c,b=None): d.rectangle((x,y,X,Y),c,b)
def oval(x,y,X,Y,c,b=None): d.ellipse((x,y,X,Y),c,b)
def poly(points,c,b=ink): d.polygon(points,c,b)
def save(name):
    path=art/(name+'.png')
    im.save(path)
    record(path,size=im.size)
def poses():
    # Draw individual expression and action details on the original 48px cat cell.
    fur='#F3F2C0'
    outline='#5C4E92'
    sheet=Image.open(root/'Art/Sprites/Characters/Cat/CatSpriteSheet.png').convert('RGBA')
    for pose in ('Wish','Blow','Tears','Wave','Sit','Cut','Cheer','Lift'):
        canvas(48,48)
        im.paste(sheet.crop((0,0,48,48)))
        if pose in ('Wish','Blow','Cheer'):
            for x in (20,27):
                rect(x-1,23,x+1,23,outline)
                if pose=='Cheer':rect(x,22,x,22,outline)
        if pose=='Blow':rect(23,24,24,25,outline)
        if pose=='Tears':
            for x in (20,27):
                rect(x,24,x,25,teal)
                d.point((x,24),cream)
        if pose=='Sit':
            for x in (19,25):oval(x,28,x+3,31,fur,outline)
        if pose in ('Wave','Cheer','Cut','Lift'):
            for x in ([28] if pose in ('Wave','Cut') else [16,28]):
                y=24 if pose in ('Wave','Cheer') else 26
                oval(x,y,x+3,28,fur,outline)
                d.point((x+1,y+1),'#E8B5AC')
        save('Cat'+pose)
    sheet=Image.open(root/'Art/Sprites/MilkMoon/CowSheet.png').convert('RGBA')
    canvas(128,80)
    im.paste(sheet.crop((0,0,128,80)))
    rect(105,25,109,29,cream)
    rect(105,28,110,28,ink)
    save('Blink')
    canvas()
    poly([(1,3),(7,5),(13,1),(13,6),(10,10),(5,11),(2,8)],cream,outline)
    d.line((4,6,7,8,10,6),pale)
    save('Wing')
    canvas()
    oval(2,3,13,12,pink)
    for x in (5,8):d.line((x,9,x+2,6),pale)
    save('Blush')
    canvas()
    rect(6,2,9,3,ink)
    poly([(5,3),(10,3),(13,11),(2,11)],butter,ink)
    rect(6,12,9,13,gold)
    save('Bell')


def performances():
    # Facial and paw keys share fixed registration points with VillagePoses.
    # Keep limbs and clothing in the source palettes.
    source=root/'Art/Sprites'
    cat=Image.open(source/'Characters/Cat/CatSpriteSheet.png').convert('RGBA')
    outline=cat.getpixel((20,23))
    fur=cat.getpixel((21,23))
    for key in ['Left','Right','Talk','Smile','Close','Reach']:
        canvas(48,48)
        im.paste(cat.crop((0,0,48,48)))
        if key in ('Left','Right','Close','Smile'):
            offset=-1 if key=='Left' else 1
            for x in (20,27):
                d.point((x,23),fur)
                if key in ('Close','Smile'):
                    rect(x-1,23,x+1,23,outline)
                    if key=='Smile':d.point((x,22),outline)
                else:d.point((x+offset,23),outline)
        if key in ('Smile','Talk'):
            rect(22,24,25,24,outline)
            rect(23,25,24,25,pink if key=='Talk' else outline)
        if key=='Reach':
            oval(28,21,31,26,fur,outline)
            rect(29,22,30,23,'#E8B5AC')
        for x in (19,25):oval(x,28,x+3,31,fur,outline)
        save('Cat'+key)
    for name,file in [('Keeper',source/'StormRoofRun/RoofKeeper.png'),('Scout',source/'CocoaCave/Forager.png')]:
        original=Image.open(file).convert('RGBA')
        keeper=name=='Keeper'
        for pose in ('Rest','Speak','Blink','Offer','Laugh'):
            canvas(48,64)
            im.paste(original,(8,10 if keeper else 14))
            if keeper:
                dark=original.getpixel((10,11))
                coat=original.getpixel((12,11))
                # bent legs and apron
                rect(14,48,34,53,(0,0,0,0))
                for a in (15,26):
                    oval(a,45,a+6,50,coat,ink)
                if pose=='Offer':
                    rect(33,37,39,45,(0,0,0,0))
                    oval(31,35,39,41,coat,ink)
                    oval(36,33,41,38,coat,ink)
                if pose in ('Blink','Laugh'):
                    for a in [18,28]:
                        rect(a,21,a+1,24,coat)
                        rect(a-1,23,a+2,23,dark)
                        if pose=='Laugh':rect(a,22,a+1,22,dark)
                if pose in ('Speak','Laugh'):
                    rect(22,28,25,30,ink)
                    rect(23,30,24,30,pink)
            else:
                # Keep the satchel on the far side and leave room for the lantern.
                rect(16,46,31,50,(0,0,0,0))
                for a in (16,25):oval(a,43,a+5,48,brown,ink)
                if pose=='Offer':
                    oval(10,36,17,41,pale,ink)
                    oval(8,34,13,39,pale,ink)
                for a in [19,26]:
                    rect(a,29,a+1,31,pale)
                    if pose in ('Blink','Laugh'):
                        rect(a-1,31,a+1,31,ink)
                        if pose=="Laugh":d.point((a,30),ink)
                    else:rect(a-1,29,a,31,ink)
                if pose in ('Speak','Laugh'):
                    rect(22,33,24,35,ink)
                    d.point((23,35),pink)
            save(name+pose)
    # Rear view at the near chair. Register the ears, scarf and apron ties
    # to the same centre as the villager's front-facing dialogue poses.
    coat=Image.open(source/'StormRoofRun/RoofKeeper.png').convert('RGBA').getpixel((12,11))
    for key in ('Back','BackOffer','BackCheer'):
        canvas(48,64)
        for x in (15,26):
            oval(x,44,x+6,50,coat,ink)
        for x in (11,32):
            raised=key=='BackCheer' or (key=='BackOffer' and x==32)
            y=29 if raised else 38
            oval(x-1,y,x+6,43,green,ink)
            oval(x-2,y-2,x+5,y+5,coat,ink)
        rect(15,33,32,47,green,ink)
        rect(16,43,31,44,pale)
        for x in (20,24):oval(x,42,x+3,45,pale,brown)
        rect(16,32,31,36,pink,ink)
        rect(17,35,30,35,pink)
        for x in (13,28):
            oval(x,13,x+6,20,coat,ink)
        oval(12,15,35,33,coat,ink)
        d.line([(16,29),(19,31),(28,31),(31,29)],brown)
        save('Keeper'+key)
    hen=Image.open('Assets/Sprites/Character/Chicken/SpriteSheetWhite.png').convert('RGBA')
    for pose in ('Rest','Speak','Blink','Offer','Laugh'):
        canvas()
        im.paste(hen.crop((0,0,16,16)))
        dark=hen.getpixel((11,4))
        if pose in ('Speak','Laugh'):
            rect(13,6,15,8,dark)
            rect(13,6,15,6,hen.getpixel((14,6)))
            rect(13,8,14,8,hen.getpixel((14,6)))
        if pose in ('Blink','Laugh'):
            d.point((11,4),hen.getpixel((10,4)))
            rect(10,5,12,5,dark)
        if pose in ('Offer','Laugh'):
            poly([(2,7),(4,9),(8,8),(9,10),(5,12),(2,10)],hen.getpixel((10,4)),dark)
        save('Hen'+pose)
    cow=Image.open(source/'MilkMoon/CowSheet.png').convert('RGBA')
    canvas(128,80)
    im.paste(cow.crop((0,0,128,80)))
    oval(109,43,120,49,ink)
    oval(112,46,118,48,pink)
    save('Moo')

def props():
    for n in range(6):
        canvas(32,32)
        oval(1,19,30,29,cream,gold)
        rect(3,12,28,23,cocoa,ink)
        oval(3,16,28,26,cocoa,ink)
        rect(4,16,27,21,cocoa)
        for y,c in [(14,pink),(11,cream)]:
            oval(3,y-5,28,y+6,c,ink)
        for x,y in [(6,13),(12,15),(22,14),(25,11)]:
            oval(x-1,y,x+1,y+3,cream)
        for x,y in [(8,10),(14,8),(22,9),(18,13)]:
            oval(x-2,y-1,x+2,y+2,pink,ink)
            rect(x,y-2,x+1,y-1,green)
        if n:
            # Reveal the plate below each removed wedge. The remaining
            # cake has a vertical cut face with a thin layer of buttercream.
            whole=im.copy()
            canvas(32,32)
            oval(1,19,30,29,cream,gold)
            oval(4,20,27,27,pale)
            angle=n*np.pi/3
            for dy in range(10,-1,-1):
                for u in range(3,29):
                    for v in range(4,19):
                        if ((u-15.5)/13)**2+((v-11)/7.5)**2>1:continue
                        if np.arctan2(v-11,u-15.5)%(2*np.pi)<angle:continue
                        if dy==0:c=whole.getpixel((u,v))
                        elif dy in (1,10):c=ink
                        elif dy==5:c=pale
                        else:c=cocoa
                        if isinstance(c,str) or c[3]:d.point((u,v+dy),c)
            for u,v in [(8,24),(18,25),(22,22)][:n]:d.point((u,v),cocoa)
        save('Cake'+str(n))
    for i in range(3):
        canvas()
        oval(6,4-i,10,11,gold)
        oval(7,7-i,9,10,light)
        save('Flame'+str(i))
        canvas()
        rect(3,10,12,14,cocoa,ink)
        rect(2,9,13,11,gold,ink)
        rect(7,4,9,9,cream,ink)
        oval(2,0,14,7,teal,ink)
        for x,y in [(5,3),(9,2),(11,5)]: rect(x,y,x+1,y+1,[cream,light,moon][i])
        save('Lantern'+str(i))
    for i in range(4):
        canvas()
        d.line([(7,14),(9+i,10),(6,7),(9,4),(9+i,2)],pale,2)
        save('Wisp'+str(i))
        canvas()
        for x in [5,9]: rect(x,12,x+1,14-i%2,gold)
        oval(1,4,12,13,butter,ink)
        oval(5,1,13,9,light,ink)
        rect(11,4,11,5,ink)
        rect(13,6,15,6,gold)
        oval(1,7-i,6,11-i,gold,ink)
        save('Sunny'+str(i))
    canvas()
    rect(6,5,9,14,pink,ink)
    d.line((7,10,8,9),cream)
    rect(7,3,7,4,ink)
    save('Candle')
    canvas()
    oval(2,10,14,14,cream,brown)
    save('Plate')
    canvas()
    poly([(3,5),(8,1),(12,5),(12,11),(3,11)],cocoa)
    rect(4,7,11,8,pale)
    rect(4,4,11,5,cream)
    rect(7,2,9,3,pink)
    save('Slice')
    canvas()
    oval(2,0,13,13,None,brown)
    rect(1,7,14,14,gold,ink)
    for y in (9,12):
        for x in range(2,13,3): rect(x,y,x+1,y,pale)
    save('Basket')
    canvas()
    rect(5,2,10,8,moon,ink)
    oval(2,5,13,15,moon,ink)
    rect(5,1,10,3,cocoa,ink)
    rect(5,8,6,10,cream)
    rect(7,10,10,12,butter)
    save('Bottle')
    canvas()
    rect(2,1,13,14,pale,ink)
    rect(3,3,12,4,pink)
    oval(5,6,8,9,green)
    oval(8,5,11,8,green)
    rect(8,8,8,12,brown)
    save('Seeds')
    canvas(64,16)
    rect(0,1,63,14,cocoa,ink)
    rect(1,2,62,12,gold,brown)
    # Compact 3x5 lettering
    glyph=dict(H='55755',O='75557',M='57755',E='74647',S='74717',W='55575',T='72222')
    x=5
    for c in 'HOME SWEET HOME':
        if c==' ': x+=2;continue
        for y,bits in enumerate(glyph[c]):
            for k in range(3):
                if int(bits)&(4>>k):d.point((x+k,5+y),ink)
        x+=4
    save('Sign')
    for name,c in [('Hat',pink),('HatMint',teal),('HatGold',butter)]:
        canvas()
        poly([(7,2),(14,14),(1,14)],c)
        rect(4,10,11,11,cream)
        oval(6,0,9,3,butter,ink)
        save(name)
    for name,c in [('Knife',cream),('Fork',pale),('Match',pink),('Wheat',butter)]:
        canvas()
        rect(7,5,8,15,brown)
        if name=='Fork':
            for x in (5,7,9):rect(x,0,x,5,c)
            rect(5,5,9,6,c)
        elif name=='Wheat':
            for j in range(4):oval(4+j%2*4,j*2,7+j%2*4,j*2+3,c)
        else:rect(6,1,9,9 if name=='Knife' else 4,c,ink)
        save(name)
    canvas()
    rect(4,4,12,13,pink,ink)
    rect(5,5,11,6,moon)
    oval(12,6,15,11,None,ink)
    save('Cup')
    canvas()
    poly([(8,0),(10,6),(15,8),(10,10),(8,15),(6,10),(0,8),(6,6)],light,gold)
    save('Star')
    canvas()
    poly([(1,5),(4,2),(7,4),(10,2),(14,5),(14,8),(7,14),(1,8)],pink)
    save('Heart')
    for i,c in enumerate((pink,butter,teal)):
        canvas()
        rect(5,4,7+i,11-i,c)
        save('Confetti'+str(i))
    canvas(96,16)
    for x in range(0,96,12):
        y=int(5*np.sin(np.pi*x/96))
        poly([(x,y),(x+11,y),(x+6,y+10)],[pink,butter,green,teal][x//12%4])
    save('Flags')
    for opened in [0,1]:
        canvas(32,32)
        rect(0,0,31,31,cocoa,ink)
        rect(3,2,28,31,moon if opened else brown,ink)
        if not opened:
            for x in (9,16,23):rect(x,3,x,30,cocoa)
            oval(23,15,26,18,butter,ink)
        save('Open' if opened else 'Door')
    canvas(64,64)
    for i in range(31): oval(i,i,63-i,63-i,(255,243,160,16+8*i))
    save('Glow')
    canvas(18,24)
    im.paste(Image.open(root/'Art/Sprites/Environment/House/BareCupboard.png'))
    for x,c in [(2,moon),(7,pink),(12,teal)]:
        rect(x,6,x+3,10,c,ink)
        rect(x,5,x+3,5,butter)
        oval(x,15,x+3,19,cream if x<10 else cocoa,ink)
    save('Full')
def music():
    rate=48000
    rng=np.random.default_rng(81)
    def start(seconds):
        nonlocal a
        a=np.zeros(round(rate*seconds))
    def note(at,midi,length,amp=1,kind='bell',bend=0):
        t=np.arange(int(length*rate))/rate
        phase=2*np.pi*440*2**((midi-69)/12)*(t+bend*t*t/length)
        v=np.sin(phase)+.18*np.sin(phase*2)+.08*np.sin(phase*3)
        if kind=='noise':v=np.convolve(rng.normal(size=len(t)),np.hanning(58)/5,'same')
        env=np.minimum(1,t/.019)*np.maximum(0,np.minimum(1,(length-t)/.055))*np.exp(-4*t/length)
        if kind=='pad':env=np.sin(np.pi*t/length)**2
        np.add.at(a,(round(at*rate)+np.arange(len(t)))%len(a),v*env*amp)
    def write(name):
        b=a*.20/max(abs(a))
        stereo=np.column_stack((b,.92*b+.08*np.roll(b,340))).astype('<f4')
        path=audio/(name+'.ogg')
        subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar','48000','-ac','2','-i','-','-fflags','+bitexact','-flags:a','+bitexact','-c:a','libvorbis','-q:a','5',str(path)],input=stereo.tobytes(),check=True)
        record(path,frames=len(a))
    a=None
    # A thumbed bass, two soft plucks and an answering celesta. Use periodic
    # envelopes which ring across the seam instead of retriggering every bar.
    for title,beat,roots,melody in [
        ('cake_theme',60/72,[48,45,41,43,48,45,41,43],
         [64,67,72,71,69,67,64,None,65,69,67,None,72,71,67,69,None,64,65,64,62,67,None,None]),
        ('party_theme',.5,[48,48,45,45,41,41,43,43,48,52,41,43,45,41,43,43],
         [72,None,76,79,76,74,72,69,None,64,67,None,69,72,77,76,None,72,71,67,69,71,74,None,
          76,72,None,71,67,64,65,69,72,74,None,71,72,76,81,79,77,76,74,71,67,None,None,None])]:
        start(beat*len(melody))
        for bar,m in enumerate(roots):
            chord=(m+12,m+15 if m in (45,52) else m+16,m+19)
            at=beat*bar*3
            note(at,m-12,beat*2.7,.58)
            note(at,m,beat*2,.32)
            for voice,k in enumerate(chord):
                note(at,k,beat*3,.12,'pad')
                note(at+beat*(1+voice*.04),k,beat*1.24,.25)
            note(at+2*beat,chord[-1],beat*1.25,.21)
            if bar%2:note(at+beat*2.5,chord[1],beat*.8,.13)
        for i,m in enumerate(melody):
            if m is None:continue
            note(i*beat,m,beat*2,.55)
            note(i*beat+.027,m+12,beat*1.3,.07)
        write(title)
    # Happy Birthday, two statements with a high music-box harmony on the repeat.
    start(28)
    for repeat in (0,13.5):
        for i,line in enumerate([[67,67,69,67,72,71],[67,67,69,67,74,72],[67,67,79,76,72,71,69],[77,77,76,72,74,72]]):
            for j,m in enumerate(line):
                at=repeat+(6*i+[0,.5,1,2,3,4,5][j])*.55
                note(at,m,.58 if j<2 else 1.25)
                if repeat:note(at,m+12,.8,.14)
        for i,m in enumerate([48,43,43,48,48,41,43,48]):
            at=repeat+i*1.65
            note(at,m,1.25,.6)
            for k in (12,16,19):note(at,m+k,1.65,.19,'pad')
    write('birthday')
    start(5)
    for i,m in enumerate([60,67,72,76,79,84]):note(i*.29,m,3,.8)
    write('end_sting')
    for key,m,duration in [('knock',51,.21),('creak',60,.65),('chime',81,1.05),('step',43,.14),('scrape',48,.45),('rustle',52,.38),('sparkle',83,.72),('scratch',58,.18),('whoosh',44,.52),('puff',47,.62),('clink',82,.37),('cut',57,.24),('pop',59,.22),('cheer',71,.94),('peep',89,.23),('photo',76,.9),('tick',72,.1),('cluck',75,.12),('hum',62,.16),('whistle',69,.16),('moo',46,.65),('mew',71,.24),('room',42,5)]:
        n=3 if key=='knock' else 1
        start(duration+(n-1)*.42)
        for j in range(n):
            noise=key in 'step scrape rustle scratch whoosh puff cut room'.split()
            note(j*.42,m,duration,1,'noise' if noise else 'bell',.18 if key in 'peep cheer mew whistle creak' else -.09)
            if key=='knock':
                note(j*.42,65,.065,.43,bend=-.14)
                note(j*.42,48,.04,.21,'noise')
            if key in ('chime','photo','sparkle'):
                note(.04,m-12,duration-.04,.58)
                note(.13,m-5,duration-.13,.38)
            if key=='cheer':
                for k in (4,7,12):note(0,m+k,duration,.5,bend=.14)
        write(key)
if __name__=='__main__':
    art.mkdir(exist_ok=True)
    audio.mkdir(exist_ok=True)
    props()
    poses()
    performances()
    from FinaleInteriors import paint
    paint(art,record)
    music()
    (art/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
