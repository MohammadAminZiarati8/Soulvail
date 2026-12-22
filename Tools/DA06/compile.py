"""Static Roslyn check using the project's pinned references. No Editor pass is inferred."""
from overlay import *
def fixtures():
    code=(root/'Tools/DA05/DA05MotionTests.cs').read_text().replace('DA05.marker','DA06.marker')
    code=code.replace('public sealed class DA05MotionTests','public sealed class DA06MotionTests')
    code=code.replace('    [Test]\n    public void SupportAtBothSpeeds', (src/'Bake.inc').read_text()+'\n\n'+(src/'Stop.inc').read_text()+'\n    [Test]\n    public void SupportAtBothSpeeds')
    code=code.replace('{state.length:R}"','{state.length:R}{_details}"')
    code=code.replace('_stream = new BinaryWriter(File.Create(Path.Combine(_out, "baked.bin")));','''using var digest = System.Security.Cryptography.SHA256.Create();
        using var buffer = new System.Security.Cryptography.CryptoStream(Stream.Null, digest, System.Security.Cryptography.CryptoStreamMode.Write);
        _stream = new BinaryWriter(new BufferedStream(buffer, 1024 * 1024));''')
    code=code.replace('        }\n    }\n\n    [Test]\n    public void MaskedSweeps','''        }
        _stream.Flush();
        buffer.FlushFinalBlock();
        File.WriteAllText(Path.Combine(_out, "ground.sha"), BitConverter.ToString(digest.Hash).Replace("-", "").ToLowerInvariant());
        _stream.Dispose();
        _stream = null;
    }

    [Test]
    public void MaskedSweeps''')
    assert 'ground.sha' in code and '{_details}' in code
    return {art/'Tests/Game/Views/DA06MotionTests.cs':code.encode()}
def check():
    assert marker.read_text()==str(root) and lane.resolve()==lane and not (lane/'Temp/UnityLockfile').exists()
    data=make('A')|fixtures()
    for p,b in data.items():
        if p.suffix=='.cs':(lane/p).write_bytes(b)
    visual=(root/art/'Tests/PlayMode/DervishVisualTests.cs').read_text()
    visual=visual[:visual.index('    private IEnumerator Capture')].replace('DervishVisualTests','DA06PlayTests')
    visual+=(src/'Camera.inc').read_text()
    (lane/art/'Tests/PlayMode/DA06PlayTests.cs').write_text(visual,newline='\n')
    from stage import audit
    audit()
    csc='C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Data/DotNetSdkRoslyn/csc.dll'
    for name,extra in [('Editor','Editor/DA06Audit.cs'),('Tests.Game','Tests/Game/Views/DA06MotionTests.cs'),('Tests.PlayMode','Tests/PlayMode/DA06PlayTests.cs')]:
        assembly='Soulvail.'+name
        rsp=next((root/'Library/Bee/artifacts').glob('*/'+assembly+'.rsp')).read_text(encoding='utf-8-sig')
        rsp=re.sub(r'^-(ref)?out:.*$', '', rsp,flags=re.M)
        rsp=rsp.replace('"Assets/_Project/Tests/','"Builds/DA06/Lane/Assets/_Project/Tests/')
        if (lane/art/extra).exists():rsp+='\n"'+str(lane/art/extra)+'"\n'
        rsp+='\n-out:"'+str(out/(assembly+'.dll'))+'"\n'
        target=out/(assembly+'.rsp')
        target.write_text(rsp)
        subprocess.run(['dotnet',csc,'@'+str(target)],check=True)
if __name__=='__main__':check()
