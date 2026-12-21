"""Decode each review frame. Check separate capture runs and synchronization."""
from stage import out, root,sha
from PIL import Image,ImageDraw
import csv
g=out/'Gallery'
for p in g.glob('*.png'):
    with Image.open(p) as im: im.verify()
    selected=root/'art/Dervish/Review'/('DA05-'+p.name)
    if selected.exists():assert sha(p)==sha(selected)
duration={}
for p in sorted(g.glob('*.webp')):
    with Image.open(p) as im:
        t=0
        for i in range(im.n_frames):
            im.seek(i)
            im.load()
            t+=im.info['duration']
        duration[p.stem]=t
        print(p.name,im.n_frames,im.size,t)
for k,t in duration.items():
    if k.endswith('Slow'):assert abs(t-4*duration[k[:-4]])<=2
for i,version in enumerate(['Before','After']):
    frames=list(csv.reader((out/version/'frames.csv').open()))
    assert len(frames)==156 and all(int(v[4])>=int(u[4])+2 for u,v in zip(frames,frames[1:]) if u[0]==v[0])
    seq=list(csv.reader((out/version/'motion.csv').open()))
    assert len(seq)==180 and all(int(v[-1])>=int(u[-1])+2 for u,v in zip(seq,seq[1:]) if u[0]==v[0])
    if i:assert [v[:-1] for v in seq]==ref
    ref=[v[:-1] for v in seq]
    png=list((out/version).glob('*.png'))
    assert len(png)==336
    for p in png:
        with Image.open(p) as im:im.verify()
    print(version,len(png),'PNGs, 156 full frames, 180 moving crops')
for idx,keys in enumerate([['Unity-'+s+'-'+str(w) for w in [1280,1920,2340] for s in ['jungle','sunscar']],['Phase1','Phase2','Extrema','Unity-Extrema','Unity-Lineup-1920','Unity-Lineup-2340']]):
    im=Image.new('RGB',(1260,1040),'#191a25')
    for j,key in enumerate(keys):
        with Image.open(g/(key+'.png')) as f:
            f.thumbnail((418,516))
            im.paste(f,(j%3*420,j//3*520))
    im.save(out/f'media{idx}.jpg',quality=95)
for k in ['jungle','sunscar']:
    with Image.open(g/('Unity-'+k+'.webp')) as src:
        board=Image.new('RGB',(1200,900))
        for i in range(12):
            src.seek(round(i*(src.n_frames-1)/11))
            frame=src.copy().crop((295,78,561,650))
            frame.thumbnail((197,448))
            board.paste(frame,(i%6*200,i//6*450))
        board.save(out/(k+'.jpg'),quality=95)

