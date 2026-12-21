"""Prepare hold-specific review media, decode native outputs and check synchronized controls."""
from stage import out,root,wide,src,sha
import csv,shutil
import numpy as np
from PIL import Image,ImageDraw,ImageFont
assert wide
base=out.parent
gallery=out/'Gallery'
code=(src/'boards.py').read_text(encoding='utf-8')
exec(code[code.index("bg="):code.index("frames=[]")])
def read(path):
    with path.open() as f:return list(csv.reader(f))
def matched():
    sets=[base/'Before',base/'After',out/'After']
    inputs=[[r[:-1] for r in read(folder/'motion.csv')] for folder in sets]
    assert len(inputs[0])==180 and inputs[0]==inputs[1]==inputs[2]
    for folder in sets:
        frames=read(folder/'frames.csv')
        assert len(frames)==156
        for seq,idx in [(frames,4),(read(folder/'motion.csv'),-1)]:
            assert all(int(b[idx])>=int(a[idx])+2 for a,b in zip(seq,seq[1:]) if a[0]==b[0])
        assert len(list(folder.glob('*.png')))==336
        for p in folder.glob('*.png'):
            with Image.open(p) as im:im.verify()
    print('All three view inputs, phase and guard values match. 1008 source PNGs verified.')
    frames=[]
    for i in range(0,360,4):
        im=board(960,404,'Jungle    /    Moving warning','UNITY PLAYMODE    /    1920 × 1080 native crops    /    Same input, fixed depth    /    3 seconds')
        for k,folder in enumerate(sets):
            with Image.open(folder/f'jungle-motion-{i}.png') as f:
                im.paste(f.crop((258,0,562,280)),(14+k*314,77))
            label(im,(18+k*314,365),['D13','DA05   /   8 directions','DA05   /   16 directions'][k],18,accent if k==2 else ink)
        frames.append(im)
    movie('Comparison',frames,3,True)
def validate():
    elapsed={}
    for path in sorted(gallery.glob('*.webp')):
        total=0
        with Image.open(path) as im:
            for i in range(im.n_frames):
                im.seek(i)
                im.load()
                total+=im.info['duration']
            print(path.name,im.size,im.n_frames,total)
        elapsed[path.stem]=total
    for name,t in elapsed.items():
        if name.endswith('Slow'):assert abs(t-4*elapsed[name[:-4]])<=2
    for folder in ['Directions','UnityWorst','Gallery']:
        for path in (out/folder).glob('*.png'):
            with Image.open(path) as im:
                im.load()
                if folder!='Gallery':
                    a=np.asarray(im)[:,:,3]
                    assert (a>251).sum()>.75*(a>0).sum(),path
    for path in (root/'art/Dervish/Review').glob('DA05-16-*.png'):
        assert sha(path)==sha(gallery/path.name[8:])
    for group,keys in enumerate([['Unity-'+s+'-'+str(w) for w in [1280,1920,2340] for s in ['jungle','sunscar']],['Phases','Unity-Extrema','Support','Unity-Lineup-1280','Unity-Lineup-1920','Unity-Lineup-2340']]):
        sheet=Image.new('RGB',(1260,1060),'#191a25')
        for i,k in enumerate(keys):
            with Image.open(gallery/(k+'.png')) as im:
                im.thumbnail((416,522))
                sheet.paste(im,(i%3*420,i//3*530))
        sheet.save(out/f'stills{group}.jpg',quality=95)
    sheet=Image.new('RGB',(1260,1068),'#191a25')
    for j,key in enumerate(['Sixteen','Unity-jungle','Unity-sunscar','Comparison']):
        with Image.open(gallery/(key+'.webp')) as src:
            for i in range(6):
                src.seek(round(i*(src.n_frames-1)/5))
                p=src.copy()
                if key.startswith('Unity'):p=p.crop((302,76,558,650))
                if key=='Sixteen':p=p.crop((0,329,499,844))
                p.thumbnail((208,292))
                sheet.paste(p,(i*210,[0,222,518,816][j]))
    sheet.save(out/'motion.jpg',quality=95)
matched()
validate()
