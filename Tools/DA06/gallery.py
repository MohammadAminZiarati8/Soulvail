from stage import *
from PIL import Image,ImageDraw,ImageFont
import csv
g=out/'Gallery'
assert g.resolve()==g
g.mkdir(exist_ok=True)
def label(im,x,y,s,size=18,c='#fcf1e5'):
    ImageDraw.Draw(im).text((x,y),s,font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',size),fill=c)
def board(w,h,title,sub):
    im=Image.new('RGB',(w,h),'#171c27')
    label(im,18,8,title,26)
    label(im,19,45,sub,16,'#92d6da')
    return im
def save(img,key,keep=False):
    img.save(g/(key+'.png'))
    if keep:shutil.copyfile(g/(key+'.png'),root/'art/Dervish/Review'/('DA06-'+key+'.png'))
def movie(frames,key,ms):
    for mult in [1,4]:
        f=g/(key+('Slow' if mult>1 else '')+'.webp')
        durations=[round((i+1)*ms*mult)-round(i*ms*mult) for i in range(len(frames))]
        frames[0].save(f,save_all=True,append_images=frames[1:],duration=durations,loop=0,quality=90,method=2)
        with Image.open(f) as check:
            dt=0
            for i in range(check.n_frames):
                check.seek(i)
                check.load()
                dt+=check.info['duration']
            assert dt==sum(durations)
def tile(im,v,n,x,y,size,shade='#dbe0e6'):
    a=Image.open(out/'Studio'/v/(n+'.png')).convert('RGBA')
    if size!=a.width:a=a.resize((size,size),Image.Resampling.LANCZOS)
    im.paste(shade,(x,y,x+size,y+size))
    im.paste(a,(x,y),a)
def studio():
    im=board(6*288+16,3*288+125,'DA06    /    The release','BLENDER    •    Front, profile, 57° orthographic    /    f15 at 60 fps    /    Crosswind f22')
    grips=board(6*260+16,645,'DA06    /    Both pivots','BLENDER    •    Left above, right below    /    Release')
    combo=[]
    for j,key in enumerate(shots):
        frames=[]
        cut=22 if j==5 else 15
        label(im,16+288*j,80,key)
        label(grips,16+260*j,80,key)
        for k,side in enumerate('lr'):
            tile(grips,'DA06',f'grip{j}-{side}',12+260*j,112+260*k,254)
        for k in range(3):tile(im,'DA06',f'{j}-{cut}-{k}',12+288*j,112+288*k,282)
        sheet=board(1172,1260,'DA06    /    '+key,'BLENDER    •    Front, profile, 57° orthographic    /    Authored frames around release')
        for q,t in enumerate((cut-2,cut,cut+2)):
            label(sheet,16+386*q,72,f'Frame {t}'+('    /    Release' if q==1 else ''))
            for k in range(3):tile(sheet,'DA06',f'{j}-{t}-{k}',9+386*q,102+386*k,382)
        save(sheet,'Cut'+str(j))
        count=15 if j==5 else 22
        for i in range(count):
            frame=board(1084,388,key+f'    /    {round(i*1000/30)} ms','BLENDER    •    D13 and DA06    /    Isolated takes at 1.4 per second    /    Crosswind hold 375 ms')
            for k,v in enumerate(['D13','DA06','D13','DA06']):
                tile(frame,v,f't{j}-{i}-{k//2}',10+k*267,83,262,'#c7cdd8' if k%2==0 else '#e4e6e8')
                label(frame,18+k*267,352,v+('    /    57°' if k>=2 else '    /    Oblique'))
            frames.append(frame)
        movie(frames,'Stroke'+str(j),1000/30)
        combo.extend(frames)
    movie(combo,'Strokes',1000/30)
    save(im,'Releases',True)
    save(grips,'Grips',True)
if __name__=='__main__':studio()
