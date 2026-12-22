"""Orthographic side and perspective Run diagnostics of the three deepest floor samples."""
from media import *
from geometry import prior
import gzip

def indices(part):
    with (out/('First.'+part)).open('rb') as f:
        n,length=np.fromfile(f,'i',2)
        return n,np.fromfile(f,'i',length).reshape(-1,3)

def draw(vertices,faces,colors,side):
    im=Image.new('RGB',(800,710),'#223344')
    d=ImageDraw.Draw(im)
    x,y,z=vertices.T
    if side:
        u=400+z*263
        v=646-y*263
        depth=x
        d.line((0,646,800,646),'#76e4ec',3)
    else:
        a=np.radians(57)
        depth=y*np.sin(a)+z*np.cos(a)
        u=400+x*4300/(16-depth)
        v=500-(y*np.cos(a)-z*np.sin(a))*4300/(16-depth)
    for i in np.argsort(depth[faces].mean(axis=1)):
        d.polygon([(u[k],v[k]) for k in faces[i]],colors[i])
    return im.resize((400,355),Image.Resampling.LANCZOS)

def main():
    space('contact',60)
    rows=list(csv.DictReader((out/'negative.csv').open()))
    assert len(rows)==69
    count,body=indices('body')
    n,fan=indices('fan')
    faces=np.vstack([body,fan+count,fan+count+n+4])
    im=board(1280,1350,'Floor exceptions   /   Baked geometry',
       'Diagnostic projections only    •    Side, Run at 57°, then heel detail at 5 px/mm    •    Cyan line marks the floor')
    for j,key in enumerate(('Unity','Stops','Live')):
        r=min((v for v in rows if v['job']==key),key=lambda v:float(v['DA08']))
        p=prior/key/'Unity'
        samples=(out/'LiveIntegrated' if key=='Live' else out/'ReplayIntegrated'/key)/'samples.csv'
        data=list(csv.DictReader(samples.open()))
        assert sha(samples)==read('verified-replay.json')[key]['samples']
        with (p/'samples.csv').open() as f:
            reduced=list(csv.DictReader(f))
        assert len(data)==len(reduced) and all(all(a[k]==v for k,v in b.items()) for a,b in zip(data,reduced))
        i,=[k for k,m in enumerate(data) if all(m[t]==r[t] for t in ('study','frame','time'))]
        with gzip.open(p.parent/'baked.gz','rb') as f:
            f.seek(i*13122*12)
            vertices=np.frombuffer(f.read(13122*12),'<f4').reshape(-1,3).astype(float)*.87
        labels=[s.split(' / ')[0] for s in (p/'surfaces.txt').read_text().splitlines()]
        assert len(labels)==count
        heel='Boot.'+r['surface'][0]
        ids=np.flatnonzero([t==heel for t in labels])
        k=ids[vertices[ids,1].argmin()]
        assert abs(vertices[k,1]*1000-float(r['DA08']))<1e-5
        colors=[('#ffaf85' if labels[a]==heel else '#72cdd4' if labels[a] in ('Boot.l','Boot.r')
                else '#97a3ba' if labels[a]=='Hair' else '#d3dbe3') if a<count else '#f7e5b7' for a in faces[:,0]]
        y=91+414*j
        label(im,22,y,f"{key}    /    {r['study']}    /    frame {r['frame']}    /    {float(r['time'])*1000:.3f} ms    /    {r['surface']}    {float(r['DA08']):.3f} mm",20,cyan)
        for col in range(2):im.paste(draw(vertices,faces,colors,col==0),(20+col*420,y+39))
        zoom=Image.new('RGB',(400,355),'#223344')
        d=ImageDraw.Draw(zoom)
        for tri in body:
            if labels[tri[0]]!=heel:continue
            d.polygon([(200+5000*(vertices[t,2]-vertices[k,2]),245-5000*vertices[t,1]) for t in tri],'#ffaf85')
        d.line((0,245,400,245),cyan,2)
        d.ellipse((195,240-5000*vertices[k,1],205,250-5000*vertices[k,1]),fill='white')
        label(zoom,22,295,'10 mm',16)
        d.line((22,325,72,325),ink,3)
        im.paste(zoom,(860,y+39))
    save(im,'Floor',False)

if __name__=='__main__':main()
