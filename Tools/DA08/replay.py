"""Replay all poses to SHA-256 sinks. Reuse a DA07 array only after exact raw agreement."""
from review import root, old, lane, assets, src, out, marker, sha, space, inputs
import sys, zipfile, re, json, gzip, hashlib

assert marker.read_text()==str(root)
with zipfile.ZipFile(old/'DA07-Review.zip') as archive:
    assert archive.read('SHA256SUMS.txt')==(old/'SHA256SUMS.txt').read_bytes()
pinned={n:h for h,n in (s.split('  ',1) for s in (old/'SHA256SUMS.txt').read_text().splitlines())}


def ref(n):
    assert sha(old/n)==pinned[n],n
    return old/n


def install():
    space(.43)
    path=assets/'Tests/Game/Views/DA08Replay.cs'
    assert not path.exists()
    s=ref('Fine/DA06MotionTests.cs').read_text().rstrip()[:-1]
    s=s.replace('DA06MotionTests','DA08Replay').replace('DA06.marker','DA08.marker')
    s=s.replace('Environment.GetEnvironmentVariable("DA05_DIRECTIONS") == "16"','true')
    s=s.replace('System.Environment.GetEnvironmentVariable("DA05_OUT")','Path.Combine(Environment.GetEnvironmentVariable("DA08_OUT"),"Replay")')
    s=s.replace('        _player = new GameObject', '''        Assert.That(Environment.GetEnvironmentVariable("DA08_LABEL"), Is.EqualTo("Replay"));
        Directory.CreateDirectory(_out);
        _digest = null;
        _details = null;
        _player = new GameObject''')
    s=s.replace('System.Environment.GetEnvironmentVariable("DA05_LABEL")','"Probe"')
    s=s.replace('string run = Environment.GetEnvironmentVariable("DA06_LABEL");','string run = "Fine";')
    s=s.replace('Environment.GetEnvironmentVariable("DA06_LABEL") == "StopDetail"','Environment.GetEnvironmentVariable("DA08_LABEL") == "Replay"')
    s=s.replace('Environment.GetEnvironmentVariable("DA06_LABEL")','"Probe"')
    s+=(src.parent/'DA07/Seven.inc').read_text().replace('Environment.GetEnvironmentVariable("DA06_LABEL")','"MotionBake"').replace('RemainingActionsAndTransitions','EntireMotion')+'\n}\n'
    s=s.replace('    private BinaryWriter _stream;','''    private BinaryWriter _stream;
    private System.Security.Cryptography.SHA256 _digest;
    private string _dir;

    private void StartHash(string dir)
    {
        _dir = dir;
        _digest = System.Security.Cryptography.SHA256.Create();
        _stream = new BinaryWriter(new BufferedStream(new System.Security.Cryptography.CryptoStream(
            Stream.Null, _digest, System.Security.Cryptography.CryptoStreamMode.Write), 1048576));
    }''')
    s=s.replace('        _stream?.Dispose();','''        _stream?.Dispose();
        if (_digest != null)
        {
            File.WriteAllText(Path.Combine(_dir, "raw.sha"), BitConverter.ToString(_digest.Hash).Replace("-", "").ToLowerInvariant());
            _digest.Dispose();
        }''')
    s,count=re.subn(r'_stream = new BinaryWriter\(new System.IO.Compression.GZipStream\(.*\n.*Fastest\)\);','StartHash(dir);',s)
    assert count==4 and 'DA06_' not in s
    path.write_text(s,newline='\n')
    assert sha(old/'B-staging.zip')==dict(inputs)['Builds/DA07/B-staging.zip']
    with zipfile.ZipFile(old/'B-staging.zip') as z:
        a=z.read('Assets/_Project/Tests/PlayMode/DervishMotionTests.cs').decode().splitlines(True)
    assert 'using var output' in a[237]
    a[237:239]=['''        using var digest = System.Security.Cryptography.SHA256.Create();
        using var sink = new System.Security.Cryptography.CryptoStream(System.IO.Stream.Null, digest, System.Security.Cryptography.CryptoStreamMode.Write);
        using var output = new System.IO.BinaryWriter(sink);
''']
    s=''.join(a).replace('DervishMotionTests','DA08Trace').replace('DA06_','DA08_').replace('B.fan','First.fan')
    s=s.replace('        _log =','''        Assert.That(System.Environment.GetEnvironmentVariable("DA08_LABEL"), Is.EqualTo("Live"));
        _log =''')
    idx=s.index('        Object.DestroyImmediate(mesh);')
    s=s[:idx]+'''        output.Flush();
        sink.FlushFinalBlock();
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "raw.sha"), System.BitConverter.ToString(digest.Hash).Replace("-", "").ToLowerInvariant());
'''+s[idx:]
    trace=assets/'Tests/PlayMode/DA08Trace.cs'
    assert not trace.exists()
    trace.write_text(s,newline='\n')


def compare():
    report={}
    for run in ('Ground','Unity','Stops','Fine','MotionBake','Live'):
        base=(out/'Replay' if run!='Live' else out)
        local=base/run if run!='Ground' else base
        raw=(local/('ground.sha' if run=='Ground' else 'raw.sha')).read_text().strip()
        with gzip.open(ref(run+'/baked.gz'),'rb') as f:
            expected=hashlib.file_digest(f,'sha256').hexdigest()
        samples=local/'samples.csv'
        table=ref(run+'/samples.csv')
        report[run]=dict(raw=raw,reference=expected,count=len(samples.read_bytes().splitlines())-1,
                         samples=sha(samples),referenceCSV=sha(table))
        print(run,report[run],flush=True)
    for n in ('Probe-support.csv','stop-detail.csv','Live-timeline.csv'):
        p=(out if n.startswith('Live') else out/'Replay')/n
        report[n]=[sha(p),sha(ref(n))]
    (out/'verified-replay.json').write_text(json.dumps(report,indent=2))
    for k,v in report.items():
        if isinstance(v,list):
            assert v[0]==v[1],k
        else:
            assert v['raw']==v['reference'] and v['samples']==v['referenceCSV'],k


if __name__=='__main__':
    {'install':install,'compare':compare}[sys.argv[1]]()
