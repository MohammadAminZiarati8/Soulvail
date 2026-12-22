"""Independently replay V5 with the original vertex stream available for comparison."""
from candidate import *
import numpy as np, gzip, csv
if sys.argv[1]=='run':
    ready()
    folder=out/'Ground'
    folder.mkdir()
    p=lane/stage.art/'Tests/Game/Views/DA06MotionTests.cs'
    s=p.read_text()
    s=s[:s.index('        using var digest =')]+'''        _stream = new BinaryWriter(new System.IO.Compression.GZipStream(File.Create(Path.Combine(_out, "baked.gz")),
            System.IO.Compression.CompressionLevel.Fastest));
'''+s[s.index('        _samples = new StreamWriter'):]
    s=s[:s.index('        _stream.Flush();')]+'    }\n\n'+s[s.index('    [Test]\n    public void MaskedSweeps'):]
    s=s.replace('!= "Probe"', '!= "Ground"').replace('GetEnvironmentVariable("DA05_OUT");','GetEnvironmentVariable("DA05_OUT") + "/Ground";')
    (folder/'DA06MotionTests.cs').write_text(s,newline='\n')
    p.write_text(s,newline='\n')
    stage.main('EditMode','Ground','BakeLocomotionAndTransitions')
elif sys.argv[1]=='compare':
    folder=out/'Ground'
    assert sha(folder/'samples.csv')==sha(prior/'samples.csv')
    data=np.memmap(stage.prior/'baked.bin','f','r',shape=(7563,13122,3))
    with gzip.open(folder/'baked.gz','rb') as fp,(folder/'deltas.csv').open('w',newline='') as log:
        wr=csv.writer(log)
        wr.writerow(['index','maxDiffMM','minYmm','fanL','fanR','boneMaxMM','v'])
        for i,base in enumerate(data):
            a=np.frombuffer(fp.read(base.nbytes),'f').reshape(-1,3)
            d=np.linalg.norm(a-base,axis=1)*870
            wr.writerow([i,d.max(),a[:9786,1].min()*870,*a[9786:-40].reshape(2,-1,3)[:,:-4,1].min(axis=1)*870,d[-40:].max(),d.argmax()])
        assert not fp.read(1)
    r=list(csv.DictReader((folder/'deltas.csv').open()))
    print(max(r,key=lambda x:float(x['maxDiffMM'])),min(r,key=lambda x:float(x['minYmm'])))
else:
    ready()
    for p,data in fixtures().items():(lane/p).write_bytes(data)
