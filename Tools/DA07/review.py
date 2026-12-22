"""Prepare a local, offline review with checked paths and frame durations."""
from media import *
import re,html
def finish():
    for ground in ['jungle','sunscar']:
        im=board(1300,1064,'DA07    /    '+ground.title(),'DIRECT UNITY PLAYMODE    •    Aerial death    /    720p scaled to fit    /    HUD, landing, wisps, dust, hold, results and Home')
        for i,k in enumerate(['fullrun16','fullrun559','fullfall15','fullfall34','fullfall142','fullfall204','fullfall220','Home']):
            path=f'mode.{ground}-air-'+('1280-' if k!='Home' else '')+k+'.png'
            a=Image.open(out/'After'/path)
            assert a.size==(1280,720)
            im.paste(a.resize((424,239),Image.Resampling.LANCZOS),(8+i%3*431,86+i//3*304))
            label(im,10+i%3*431,334+i//3*304,['Protected','Finale cut','150 ms','340 ms','1420 ms','2040 ms','2200 ms','Home'][i])
        save(im,ground+'-end')
    for ground in ['jungle','sunscar']:
        for width in (1280,1920,2340):
            keys=sorted((out/'After').glob(f'mode.{ground}*-{width}-full*.png'))
            im=board(1280,95+((len(keys)+4)//5)*177,ground.title()+f'    /    {width} px','DIRECT UNITY PLAYMODE    •    Full frame index    /    Numbered by 10 ms simulation ticks')
            for i,p in enumerate(keys):
                with Image.open(p) as pic:
                    assert pic.size==(width,720 if width==1280 else 1080)
                    pic.thumbnail((248,140))
                    x,y=6+i%5*254,78+i//5*177
                    im.paste(pic,(x,y))
                    label(im,x,y+142,p.stem.split('-',1)[1],13)
            save(im,ground+'-'+str(width))
def validate():
    images=[]
    for d in ['Before','After','Home','Panel','Visual','Gallery','Studio','MotionBake/Preview','MotionBake/Worst','Fine/Worst']:
        for p in sorted((out/d).rglob('*')):
            if p.suffix.lower() not in ('.png','.jpg','.webp'):continue
            with Image.open(p) as im:
                total=0
                n=getattr(im,'n_frames',1)
                for i in range(n):
                    im.seek(i)
                    im.load()
                    total+=im.info.get('duration',0)
                if p.suffix=='.webp':
                    assert total>0 and n>1 and im.info.get('loop')==0
                images.append([p.relative_to(out).as_posix(),*im.size,n,total,sha(p)])
    with (out/'decoding.csv').open('w',newline='') as fp:
        wr=csv.writer(fp)
        wr.writerow(['file','width','height','decoded','ms','sha256'])
        wr.writerows(images)
    films={n:t for n,x,y,f,t,h in images if t}
    for path,t in films.items():
        if 'Slow' not in path:assert abs(films[path[:-5]+'Slow.webp']-4*t)<=2
    print(len(images),len(films))
def index():
    lines=['''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>DA07 • Motion review</title>
<style>body{background:#121822;color:#f6f1e7;font:17px/1.48 system-ui;margin:3vw auto;width:min(95vw,1150px)}
a{display:inline-block;color:#87e2dc;padding:.45em .7em;background:#222b3b;text-decoration:none;border-radius:6px;margin:.2em}
a:hover,a:focus{background:#344664}h1{font-size:clamp(34px,5vw,58px);margin-bottom:0}h2{margin-top:2em}
img{display:block;max-width:100%;margin:auto}figure{margin:1em 0;min-height:240px;background:#171c27}small{color:#aac9cb}</style>
<h1>DA07 · Motion review</h1><p>Staged only. The earlier floor and warning findings remain open.</p>
<figure><img id="film" alt="Selected review" src="Gallery/Studio.webp"></figure>
<p>Choose a clip or still below to inspect it here. Open the image in a new tab for native pixels.</p>''']
    def link(p,title=None,show=False):
        assert (out/p).is_file(),p
        return '<a '+('class="view" ' if show else '')+'href="'+p+'">'+html.escape(title or p)+'</a>'
    for title,keys,sub in [
        ('Blender',['Studio',*['Take'+str(i) for i in range(7)]],'D13 above and DA07 below. Each character uses its own rig. Read the contact sheets for exact event frames.'),
        ('Staged PlayMode highlights',['Air','Damage','End'],'Jungle and The Sunscar. Short excerpts from the combat and death clocks.'),
        ('Unity PlayMode',[ground+'-'+key for ground in ('jungle','sunscar') for key in ('control','air','ground')],'D13 left and DA07 right. The attack control also includes DA06 in the centre. Air includes Finale. Ground keeps it off.'),
        ('Unity geometry projections',['Diagonals','Cuts','Turn','Landing'],'Baked vertex samples. The isolated Animator does not apply the view pivot or draw effects.')]:
        lines.append('<h2>'+title+'</h2><p>'+sub+'</p>')
        for k in keys:
            name=labels[int(k[-1])] if k.startswith('Take') else k.replace('-',' ').title()
            lines.append('<div>'+link('Gallery/'+k+'.webp',name,True)+link('Gallery/'+k+'Slow.webp','¼ speed',True)+'</div>')
    lines.append('<h2>Stills and technical diagrams</h2>')
    for p in sorted(g.glob('*.png')):lines.append(link('Gallery/'+p.name,p.stem,True))
    lines.append('<h2>Direct 720p PlayMode captures with cover and HUD</h2>')
    for p in sorted((out/'Visual').glob('*.jpg')):lines.append(link('Visual/'+p.name,p.stem,True))
    lines.append('<h2>Measurements and tests</h2>')
    for key in ['README.md','results.txt','contacts.csv','warning-summary.csv','release.csv','traces.csv','capture-match.csv','MotionBake/extrema.csv','phase-minima.csv','support.csv','decoding.csv','staged-diff.txt']:
        lines.append(link(key))
    lines.append('''<script>document.querySelectorAll('a.view').forEach(a=>a.onclick=e=>{
if(e.ctrlKey||e.shiftKey||e.metaKey)return
e.preventDefault()
const im=document.getElementById('film')
im.src=a.href
im.scrollIntoView({block:'center'})
})</script></html>''')
    (out/'Review.html').write_text('\n'.join(lines),encoding='utf8')
if __name__=='__main__':
    for op in sys.argv[1:]:globals()[op]()
