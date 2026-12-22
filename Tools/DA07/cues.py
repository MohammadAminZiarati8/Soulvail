"""Sample exact cue frames separately from the thirty hertz review film."""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'studio.py').read_text().split('for j,act in enumerate(names):')[0])
import csv
with (out/'cue-frames.csv').open('w',newline='') as fp:
    log=csv.writer(fp)
    log.writerow(['index','clip','frame','ms','cue'])
    for i,(act,f,t,n) in enumerate([
        ('Wind Glide',3,50,'Dip'),('Wind Glide',7.5,125,'Protection ends'),('Glide Back',15,250,'Bank'),
        ('Glide Left',28,466.67,'Landing'),('Glide Right',30,500,'Travel ends'),
        ('Grand Finale',15,250/1.4,'Forward Twin'),('Flinch',3,50,'Recoil'),('Flinch',15,250,'Recovery'),
        ('Death',9,150,'Grounded'),('Death',20.4,340,'Tip wisps'),('Death',59,59000/60,'Bow'),
        ('Death',85.2,1420,'Dust'),('Death',90,1500,'Side'),('Death',108,1800,'Hold')]):
        log.writerow([i,act,f,t,n])
        for j,(yaw,tilt) in enumerate([(0,3),(90,4),(0,57)]):
            draw(f'cue{i}-{j}',act,f,yaw,tilt,(.42 if act=='Death' else 0,0,1.15),4.15 if act=='Death' else 3.32,288)
