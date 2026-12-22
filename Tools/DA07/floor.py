from surfaces import *
for key in sys.argv[1:]:
    folder=out/key
    records=rows(folder/'samples.csv')
    bad=[]
    with (folder/'floor-check.csv').open('w',newline='') as fp:
        log=csv.writer(fp)
        log.writerow([*records[0],'nearest','distanceMM','lowFanMM','tailZ','peakY'])
        for i,(skin,fan,bones) in enumerate(samples(folder,records)):
            a=records[i]
            line=[*a.values(),names[skin[:,1].argmin()],skin[:,1].min()*870,fan[:,:,1].min()*870,skin[:,2].min(),skin[:,1].max()]
            log.writerow(line)
            if skin[:,1].min()<0 or int(a['outside']) or fan[:,:,1].min()<0:bad.append(line)
    print(key,len(bad))
    for study in sorted(set(r[0] for r in bad)):
        print(study,min((r for r in bad if r[0]==study),key=lambda r:r[-4])[1:4],min(float(r[-4]) for r in bad if r[0]==study))
