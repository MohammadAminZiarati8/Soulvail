"""Adapt DA07's triangle kernel to consume fresh unrounded Unity vertices through stdin."""
from studio import *
from refit import refit
from poses import snapshots
import numpy as np
import csv

extra = """
foreach (var side in new[] { ".l", ".r" })
{
    foreach (var guard in new[] { "Arm.l.Guard", "Arm.l.Guard.001", "Arm.r.Band" })
    {
        pairs.Add(("Fan"+side, guard));
        pairs.Add(("Hand"+side, guard));
        pairs.Add(("Arm"+side+".Bracer", guard));
    }
    pairs.Add(("Fan"+side, "Wrap.Diamond"));
    pairs.Add(("Arm"+side, "Wrap.Diamond"));
    pairs.Add(("Hand"+side, "Wrap.Diamond"));
    foreach (var part in new[] { "Head", "Hair", "Torso", "Wrap", "Hand"+side })
        pairs.Add(("Arm"+side+".Binding.001", part));
    foreach (var part in new[] { "Head.Vane", "Head.Vane.001", "Head.Vane.002", "Head.Vane.003" })
        pairs.Add(("Fan"+side,part));
}
foreach (var guard in new[] { "Arm.l.Guard", "Arm.l.Guard.001", "Arm.r.Band" })
    foreach (var part in new[] { "Head", "Head.Veil", "Head.Cheek lock", "Hair", "Wrap" })
        pairs.Add((guard,part));
"""
floor = """
        foreach (var side in new[]{"l","r"})
        {
            var boot = parts["Boot."+side];
            float height = float.MaxValue;
            foreach (var j in boot)
                height = Math.Min(height, triangles[j/3].Min.Y);
            result.Add(height.ToString("R"));
        }
        foreach (var name in new[]{"Fan.l","Fan.r","Head","Wrap","Hair","Arm.l","Arm.r","Vane"})
            result.Add(parts[name].Min(j => triangles[j/3].Min.Y).ToString("R"));
"""
pipe = """
    private System.Diagnostics.Process _kernel;
    private System.IO.Stream Connect(string dir)
    {
        string folder = System.Environment.GetEnvironmentVariable("B02_OUT");
        string key = System.IO.Path.GetFileName(dir);
        if (key == "ReplayIntegrated") key = "Ground";
        if (key == "LiveIntegrated") key = "Live";
        var config = new System.Diagnostics.ProcessStartInfo(
            System.IO.Path.Combine(folder, "Kernel", "Sweep.exe"), key)
        {
            WorkingDirectory = folder,
            RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true
        };
        _kernel = System.Diagnostics.Process.Start(config);
        return _kernel.StandardInput.BaseStream;
    }
    private void Finish()
    {
        if (_kernel == null) return;
        _kernel.WaitForExit();
        Assert.That(_kernel.ExitCode, Is.Zero);
        _kernel.Dispose();
        _kernel = null;
    }
"""

def build(tag,rig):
    folder=out/'Geometry'
    folder.mkdir(exist_ok=True)
    for ext in ['body','fan']:
        shutil.copyfile(out/(tag+'.'+ext),folder/('B.'+ext))
    d=read(rig+'/Dervish_Body.json')
    with (folder/'B.body').open('rb') as f:
        n,m=np.fromfile(f,'i',2)
        tri=np.fromfile(f,'i',m).reshape(-1,3)
        coords=np.fromfile(f,'f',n*3).reshape(n,3)
    v=np.array(d['vertices'])*[-1,1,1]
    mapping={tuple(obj):key for obj,key in zip(v,d['parts'])}
    names=[]
    for p in coords:
        key=mapping.get(tuple(p))
        if key is None:
            err=np.sum((v-p)**2,axis=1)
            assert err.min()<1e-11
            key=d['parts'][err.argmin()]
        names.append(key)
    # Coincident fingertips have separate split normals. Recover their part via adjacency.
    for i,j,k in tri:
        if names[i]==names[j]==names[k]:continue
        assert {names[i][-1],names[j][-1],names[k][-1]}=={'2','3'}
        assert all('Curl' in names[u] for u in (i,j,k))
        label=max((names[i],names[j],names[k]),key=[names[i],names[j],names[k]].count)
        for u in (i,j,k):names[u]=label
    assert all(names[i]==names[j]==names[k] for i,j,k in tri)
    (folder/'surfaces.txt').write_text('\n'.join(names)+'\n')
    s=(root/'Builds/DA07/Fine/Unity/Clearance.cs').read_text()
    s=s[s.index('// Standalone'):].replace('Builds/DA07/Fine/Unity','Geometry')
    s=s.replace('Part(group, i);','Part(group, i); if (group == "Head" && label.StartsWith("Vane")) Part("Vane", i);')
    s=s.replace('var lines = File.ReadAllLines(Path.Combine(dir, "samples.csv"))',extra+'''
var lines = File.ReadAllLines(Path.Combine("..","DA07",args[0],"Unity", "samples.csv"))''')
    s=s.replace('reports[k] =',floor+'        reports[k] =').replace('Path.Combine(dir, "clearance.csv")','Path.Combine(dir, args[0]+".csv")')
    s=s.replace('p.Item2)) }.Concat','p.Item2)) + ",soleL,soleR,fanL,fanR,head,wrap,hair,armL,armR,vane" }.Concat')
    s=s.replace('var triangles = new Tri[indices.Length / 3];',snapshots+'var triangles = new Tri[indices.Length / 3];')
    (folder/'Sweep.cs').write_text(refit(s))
    (folder/'Sweep.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><OutputType>Exe</OutputType></PropertyGroup></Project>')
    subprocess.run(['dotnet','build',folder/'Sweep.csproj','-c','Release','-o',out/'Kernel'],check=True)

def install(tag):
    ready()
    p='Tests/Game/Views/DA08Replay.cs'
    s=source(p).replace('private void StartHash',pipe+'    private void StartHash')
    # Allow wall time for the added offline triangle solver. Simulation steps and tolerances stay fixed.
    assert s.count('[Test]')==6
    s=s.replace('[Test]','[Test, NUnit.Framework.Timeout(1200000)]')
    s=s.replace('Stream.Null, _digest','Connect(dir), _digest').replace('Stream.Null, digest','Connect(_out), digest')
    s=s.replace('_stream?.Dispose();','_stream?.Dispose(); Finish();')
    s=s.replace('_view = hero.GetComponent',apply('hero')+' _view = hero.GetComponent')
    (assets/p).write_text(s)
    p='Tests/PlayMode/DA08Trace.cs'
    s=source(p).replace('private GameObject _reference;',pipe+'    private GameObject _reference;')
    s=s.replace('System.IO.Stream.Null, digest','Connect(folder), digest').replace('sink.FlushFinalBlock();','sink.FlushFinalBlock(); output.Dispose(); Finish();')
    s=s.replace('_reference = Object.Instantiate(body);',apply('_view')+' _reference = Object.Instantiate(body);').replace('First.fan',tag+'.fan')
    (assets/p).write_text(s)

if __name__=='__main__':
    tag,rig,*steps=sys.argv[1:]
    if 'build' in steps:build(tag,rig)
    if 'install' in steps:install(tag)
    if 'fine' in steps:run('ReplayIntegrated','EditMode','DA08Replay.RemainingActionsAndTransitions')
    if 'replay' in steps:run('ReplayIntegrated','EditMode','DA08Replay',minimum=155)
    if 'live' in steps:run('LiveIntegrated','PlayMode','DA08Trace.LiveSweep',minimum=118)
