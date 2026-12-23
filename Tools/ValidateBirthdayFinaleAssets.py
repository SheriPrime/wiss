"""Check the generated files and decoded Vorbis output, including loop lengths."""
import json,hashlib,subprocess
from pathlib import Path
from PIL import Image
import numpy as np
from GenerateBirthdayFinaleAssets import art,audio,palette,root

def decode(path):
    return subprocess.check_output(['ffmpeg','-loglevel','error','-i',path,'-f','f32le','-'])

def verify():
    files=json.loads((art/'manifest.json').read_text())
    paths=set(art.glob('*.png'))|set(audio.glob('*.ogg'))
    assert paths=={Path(info['path']) for info in files.values()}
    colors=set(palette)
    from FinaleInteriors import swatches
    colors.update(value.upper() for value in swatches)
    with Image.open(root/'Art/Sprites/Environment/House/BareCupboard.png') as source:
        existing={p[:3] for p in source.convert('RGBA').get_flattened_data()}
    for path in ('Characters/Cat/CatSpriteSheet','MilkMoon/CowSheet'):
        existing.update(p[:3] for p in Image.open(root/'Art/Sprites'/(path+'.png')).convert('RGBA').get_flattened_data())
    for file in [root/'Art/Sprites/StormRoofRun/RoofKeeper.png',root/'Art/Sprites/CocoaCave/Forager.png',Path('Assets/Sprites/Character/Chicken/SpriteSheetWhite.png')]:
        existing.update(p[:3] for p in Image.open(file).convert('RGBA').get_flattened_data())
    for name,info in files.items():
        p=Path(info['path'])
        assert hashlib.sha256(p.read_bytes()).hexdigest()==info['sha'],name
        if p.suffix=='.png':
            im=Image.open(p).convert('RGBA')
            assert list(im.size)==info['size'] and (name=='Full' or all(x%16==0 for x in im.size)),name
            for _,rgba in im.getcolors():
                rgb=rgba[:3]
                if not rgba[3]:continue
                assert bytes(rgb).hex().upper() in colors or (name=='Full' or name.startswith(('Cat','Keeper','Scout','Hen','Moo')) or name in ('Blink','Wing')) and rgb in existing,(name,rgba)
                assert rgba[3]==255 or name in ('Glow','Patina') and rgba[3]%8==0,name
        else:
            stream=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_streams','-of','json',p]))['streams'][0]
            assert stream['sample_rate']=='48000' and stream['channels']==2 and stream['codec_name']=='vorbis',name
            assert int(stream['duration_ts'])==info['frames'],name
            samples=np.frombuffer(decode(p),dtype='<f4')
            assert 0<abs(samples).max()<=10**(-12/20),name
    for name,seconds in [('cake_theme',20),('party_theme',24),('birthday',28)]:
        assert files[name]['frames']==seconds*48000
    print('Validated',len(files),'finale assets')
if __name__=='__main__':verify()
