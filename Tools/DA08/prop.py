"""Use the imported rigid vertex tables in PlayMode. Never change importer readability."""
from review import root,out,lane,assets,marker,space,sha
assert marker.read_text()==str(root)
space(1.7)
source=assets/'Tests/PlayMode/CleanDA08.cs'
assert sha(source)=='7a944faa31dc6e602b08e360878efaafb633356758659073e6049bdf3ef7d434'
assert sha(out/'First.fan')==sha(out/'Second.fan')=='0300ded4e9b3dd79e505d1a5e385afe923aca833f4fa8f3dd9a3b4d47b356e43'
assert sha(out/'D13.fan')=='a8133fba06697d1f4efea766835fe0b1a269e3d548f0212818f07d5439911b87'
save=out/'Probe-Unreadable.cs.txt'
assert not save.exists()
save.write_bytes(source.read_bytes())
s=source.read_text().replace('    private bool _blocked;', '    private bool _blocked;\n    private Vector3[] _rigid;')
s=s.replace('        var opt = typeof(MeshRenderer)', '''        var prop = fans[0].GetComponent<MeshFilter>().sharedMesh;
        Assert.That(fans[1].GetComponent<MeshFilter>().sharedMesh, Is.SameAs(prop));
        _rigid = new Vector3[prop.vertexCount];
        var table = System.Environment.GetEnvironmentVariable("DA08_LABEL").EndsWith("D13") ? "D13.fan" : "First.fan";
        using (var data = new System.IO.BinaryReader(System.IO.File.OpenRead(
            System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("DA08_OUT"), table))))
        {
            Assert.That(data.ReadInt32(), Is.EqualTo(prop.vertexCount));
            int count = data.ReadInt32();
            Assert.That(count, Is.EqualTo((int)prop.GetIndexCount(0)));
            data.BaseStream.Seek(count * sizeof(int), System.IO.SeekOrigin.Current);
            for (int i = 0; i < _rigid.Length; ++i)
                _rigid[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
        }
        var opt = typeof(MeshRenderer)''')
s=s.replace('fan.sharedMesh.vertices, fan.transform','_rigid, fan.transform')
s=s.replace('        yield return null;\n    }\n\n    // Advance the paused','''        yield return null;
        _animator.Rebind();
        _animator.Play("Base Layer.Locomotion", 0, 0f);
        _animator.Update(0f);
    }

    // Advance the paused''')
assert s.count('_animator.Play("Base Layer.Locomotion", 0, 0f);')==2
assert 'fan.sharedMesh.vertices' not in s
source.write_text(s,newline='\n')
