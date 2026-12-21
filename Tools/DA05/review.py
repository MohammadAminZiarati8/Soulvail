"""Validate and index Blender preflight material without writing any live game asset."""
from stage import out,root,old,sha,lane,art
from PIL import Image,ImageDraw,ImageFont
import csv,math,re,shutil,zipfile
gallery=out/'Gallery'
def data(name):
    with (out/name).open() as f:
        return list(csv.DictReader(f))
def worst():
    items=['FastTurn19','FastTurn195','FastTurn168','Node1163','Turn113','Node262','Acquire165','Idle124']
    captions=['Start   /   0.61 mm toe','Stop   /   3.84 mm heel','Ribbon   /   45.30 mm','Boots   /   8.52 mm',
              'Cuffs   /   22.64 mm','Rear panel   /   110.57 mm','Guard lowering   /   1.07 mm','Guard to head   /   350.47 mm']
    im=Image.new('RGB',(1492,1200),'#191a25')
    d=ImageDraw.Draw(im)
    def title(x,y,t,size=18,c='#f5ebe1'):
        d.text((x,y),t,font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',size),fill=c)
    title(20,12,'Selected extrema    /    Front, profile, 57°',30)
    title(20,60,'BLENDER     /     Studio projections     /     Numeric gaps from surface tests at Run 0.87     /     Times and groups in floor.csv and minima.csv',18,'#eba6a4')
    for j,key in enumerate(items):
        x,y=17+736*(j//4),111+(j%4)*270
        title(x,y,captions[j])
        title(x+476,y,re.sub(r'([a-z])(\d+)$', r'\1   /   \2',key) if not key.startswith(('Node','Idle')) else key[:-2]+'   /   '+key[-2:],16,'#eba6a4')
        for k in range(3):
            f=Image.open(out/'Worst'/f'{key}-{k}.png').resize((232,232),Image.Resampling.LANCZOS)
            box=Image.new('RGB',f.size,'#dad9de')
            box.paste(f,mask=f.getchannel('A'))
            im.paste(box,(x+k*240,y+30))
    im.save(gallery/'Extrema.png')
def media():
    sheet=Image.new('RGB',(1200,7*124),'#1c1c24')
    for j,key in enumerate(['Match','Bearings','Peace','Guard','Support','Grips','Transitions']):
        path=gallery/(key+'.webp')
        with Image.open(path) as src:
            t=0
            for i in range(src.n_frames):
                src.seek(i)
                src.load()
                t+=src.info['duration']
                for k in range(6):
                    if i==round((src.n_frames-1)*k/5):
                        a=src.copy()
                        a.thumbnail((198,122))
                        sheet.paste(a,(200*k,j*124))
            print(key,src.n_frames,t)
        slow=gallery/(key+'Slow.webp')
        if slow.exists():
            with Image.open(slow) as src:
                total=0
                for i in range(src.n_frames):
                    src.seek(i)
                    src.load()
                    total+=src.info['duration']
                assert abs(total-t*4)<=2
    sheet.save(out/'movies.jpg',quality=93)
    for f in gallery.glob('*.png'):
        with Image.open(f) as im: im.verify()
    for key in ['Support-traces','Extrema','Phase1','Phase2']:
        shutil.copyfile(gallery/(key+'.png'),root/'art/Dervish/Review'/('DA05-'+key+'.png'))
def checks():
    for key in ['A_Dervish.fbx','reach.csv']:
        assert sha(out/'A'/key)==sha(out/'B'/key)
        print(key,sha(out/'A'/key))
    p=art/'Animation/Clips/A_Dervish.fbx.meta'
    before=(root/p).read_text()
    after=(lane/p).read_text()
    assert after.splitlines()[1]==before.splitlines()[1]
    clips=re.findall('    - serializedVersion: 16\n.*?additiveReferencePoseFrame: 0\n',after,re.S)
    assert len(clips)==9 and all(c in before and 'loopTime: 1' in c for c in clips)
    for c in clips:
        name,sub=re.search('name: (.*)\n.*\n      internalID: (.*)',c).groups()
        assert ' '+sub+' AnimationClip '+name in (old/'D13.ids').read_text()
        print(name,sub)
    reach=data('A/reach.csv')
    print('margin',min(reach,key=lambda r:float(r['margin'])))
    assert all(float(r['margin'])>0 for r in reach)
    rows=data('Blender/floor.csv')
    assert len(rows)==2784
    for k in list(rows[0])[3:]:
        v=(max if k.startswith(('outside','pivot','drift')) else min)(rows,key=lambda x:float(x[k]))
        print(k,v['study'],v['frame'],float(v[k])*870)
    assert all(float(v['minY'])>=0 and int(v['outside'])==0 and float(v['gapX'])>0 for v in rows)
    minima=data('Blender/minima.csv')
    for k in sorted(set(r['pair'] for r in minima)):
        v=min([a for a in minima if a['pair']==k],key=lambda x:float(x['minRig']))
        print(k,v['study'],v['frame'],v['time'],float(v['minRig'])*870)
        if 'Handle' in k: assert float(v['maxRig'])==0
    for side in ['.l','.r']:
        assert all(float(v['minRig'])>.001 for v in minima if v['pair'].startswith(('Cap'+side+'/','WebBlade'+side+'/')))
        assert all(float(v['maxRig'])==0 for v in minima if v['pair'].startswith('Handle'+side+'/'))
    first=data('first-minima.csv')
    assert any(v['pair']=='Fan.r/Hair.Lower ribbon' and int(v['contacts'])>0 for v in first)
    assert any(float(v['minY'])<-.01 for v in data('first-floor.csv'))
    rows=data('support-worst.csv')
    for parity in [0,1]:
        subset=[r for r in rows if int(float(r['bearing'])/22.5)%2==parity]
        print('halfway' if parity else 'nodes',max(subset,key=lambda r:float(r['maxMM'])))
        print('over limit',sum(float(r['maxMM'])>=6 for r in subset),'of',len(subset))
if __name__=='__main__':
    worst()
    media()
    checks()

