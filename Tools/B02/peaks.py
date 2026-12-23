"""Audit the exact DA09 warning mask changes with unmodified threshold and pixel window."""
from review import *

def peak():
    a,b=load('DA09'),load('B02')
    im=board(1300,795,'Sunscar    /    Pixels at the two moving peaks',
             '5x nearest sampling    /    Blue regains warning visibility, pink loses it    /    Exact same threshold, window and warning')
    rows=[]
    for i,n in enumerate(['mode.sunscar-ground-1920-run16.png','mode.sunscar-1920-t500.png']):
        def patch(g,p):return g.load(p+n)[184:376,196:404].astype('i')
        def change(a,b):return np.abs(a-b).max(axis=2)>12
        warning=patch(a,'danger-')
        floor=patch(a,'ground-')
        assert np.array_equal(warning,patch(b,'danger-')) and np.array_equal(floor,patch(b,'ground-'))
        mask=change(warning,floor)
        if i:mask&=warning[:,:,0]-warning[:,:,1]>125
        front,back=patch(a,''),patch(b,'')
        current=back.copy()
        for kind,p in [('full',''),('model','model-')]:
            x=mask&change(patch(a,p),warning)
            y=mask&change(patch(b,p),warning)
            print(n,kind,x.sum(),y.sum(),'lost',(y&~x).sum(),'regained',(x&~y).sum())
            for sign,diff,col in [('lost',y&~x,(255,0,147)),('regained',x&~y,(0,198,255))]:
                for v,u in zip(*diff.nonzero()):
                    rows.append([n,kind,sign,u+196,v+184,*front[v,u],*back[v,u]])
                if kind=='full':current[diff]=col
        y=90+351*i
        label(im,18,y,('run16    /    Area','t500    /    Rim')[i],20,cyan)
        for k,img in enumerate([front,back,current]):
            label(im,18+k*425,y+35,['DA10','Bladedancer','Changed mask pixels'][k],16)
            raw=Image.fromarray(img.astype('uint8')).crop((43,82,127,138))
            im.paste(raw.resize((420,280),Image.Resampling.NEAREST),(18+k*425,y+62))
    with (out/'Results/peakPixels.csv').open('w',newline='') as fp:
        csv.writer(fp).writerows([['frame','pass','change','x','y','oldR','oldG','oldB','newR','newG','newB'],*rows])
    save(im,'PeakPixels',False)

if __name__=='__main__':peak()
