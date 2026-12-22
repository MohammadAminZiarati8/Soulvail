"""Direct PlayMode control. Uses only D13 captures and real event counts."""
from gallery import *
data={r[0]:r[1:] for r in csv.reader((out/'Before/frames.csv').open())}
frames=[]
for t in range(0,840,4):
    im=board(960,590,f'D13    /    PlayMode control    /    {t/100:.2f} s',
             'DIRECT UNITY CAPTURE    •    Jungle and The Sunscar    /    D13 body and controller only')
    for j,key in enumerate(['jungle','sunscar']):
        n=f'mode.{key}-1920-t{t}.png'
        picture=Image.open(out/'Before'/n).convert('RGB')
        im.paste(picture.crop((68,78,532,542)),(12+j*472,78))
        record=data[n]
        label(im,18+j*472,550,f'Waves {record[7]}    Hits {record[8]}    Flow {record[9]}    Charges {record[10]}',17)
    frames.append(im)
movie(frames,'D13',40)
