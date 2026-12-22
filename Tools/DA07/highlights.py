from media import *
def reel():
    for k,events in [
        ('Air',[('run',0,80),('run',272,336),('run',544,636)]),
        ('End',[('fall',4,220)]),
        ('Damage',[('run',84,112),('run',148,188),('run',220,260)])]:
        frames=[]
        for kind,start,end in events:
            for i in range(start,end+1,4):
                title='Glide' if i<84 else 'Absorbed' if i<126 else 'Overflow' if i<200 else 'Periodic' if i<268 else 'Crosswind' if i<400 else 'Finale'
                if kind=='fall':title='Interrupted Glide'
                im=board(734,412,f"{title}    /    {((i+1) if kind=='run' else i)*10} ms",'DIRECT UNITY PLAYMODE    •    DA07    /    Jungle and The Sunscar    /    Native pixels')
                for j,ground in enumerate(('jungle','sunscar')):
                    p=out/'After'/f'mode.{ground}-air-1920-{kind}{i}.png'
                    im.paste(Image.open(p).crop((120,132,480,460)),(4+365*j,78))
                frames.append(im)
        if k=='End':
            frames=frames[:-4]
            for event in ('1920-fullfall220','Home'):
                im=board(734,412,'Results' if event!='Home' else 'Home','DIRECT UNITY PLAYMODE    •    DA07    /    Full frames scaled to fit')
                for j,ground in enumerate(('jungle','sunscar')):
                    a=Image.open(out/'After'/f'mode.{ground}-air-{event}.png')
                    im.paste(a.resize((360,203),Image.Resampling.LANCZOS),(4+365*j,135))
                frames.extend([im]*15)
        movie(frames,k,40)
def cues():
    im=board(1270,1180,'DA07    /    Effect timing','DIRECT UNITY PLAYMODE    •    1080p crops    /    Jungle    /    Lethal during unprotected flight')
    for j,(k,v) in enumerate([(15,'Landing'),(16,'Shadow gone'),(34,'Wisp threshold'),(36,'Tip wisps'),(142,'Dust threshold'),(144,'Dust'),(180,'Settle'),(204,'Hold')]):
        a=Image.open(out/'After'/f'mode.jungle-air-1920-fall{k}.png')
        x,y=8+315*(j%4),80+318*(j//4)
        im.paste(a.crop((145,132,455,410)),(x,y))
        label(im,x+4,y+282,f'{v}    /    {10*k} ms',15)
    for j,n in enumerate(['1920-fullfall220','Home']):
        a=Image.open(out/'After'/f'mode.jungle-air-{n}.png')
        im.paste(a.resize((624,351),Image.Resampling.LANCZOS),(8+j*630,739))
        label(im,10+j*630,1100,['Results    /    2200 ms    /    Scaled','Home    /    Scaled'][j])
    save(im,'Effects',True)
if __name__=='__main__':reel();cues()
