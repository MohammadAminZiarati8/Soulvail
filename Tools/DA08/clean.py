"""Create the second, explicitly isolated, camera fixture inside the lane only."""
from review import root,out,lane,assets,marker,space,sha,src
assert marker.read_text()==str(root)
space(1.7)
source=assets/'Tests/PlayMode/MatchedDA08.cs'
dest=source.with_name('CleanDA08.cs')
assert not dest.exists()
s=source.read_text().replace('MatchedDA08','CleanDA08')
s=s.replace('        _warning.OnSpawn();','''        _warning.OnSpawn();
        // Keep the two original prop renderers out of the resident batch. Otherwise a
        // repeated Camera.Render in this same frame retains both even on bare ground.
        var fans = _pose.GetComponentsInChildren<MeshRenderer>(true)
            .Where(r => r.GetComponentsInParent<Transform>().Any(t => t.name is "WarFan.l" or "WarFan.r")).ToArray();
        Assert.That(fans.Length, Is.EqualTo(2));
        var opt = typeof(MeshRenderer).GetProperty("allowGPUDrivenRendering",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var r in fans.Concat(_pool.Select(f => f.GetComponent<MeshRenderer>())).Append(_wind.GetComponent<MeshRenderer>()))
        {
            opt.SetValue(r, false);
            Assert.That((bool)opt.GetValue(r), Is.False);
        }
        yield return null;
        yield return null;''')
s=s.replace('        var warningWasActive', '''        var visible = group.Select(r => r.enabled).ToArray();
        var warningWasActive''')
for key in ('magic','body'):
    s=s.replace('foreach (var renderer in '+key+')\n                renderer.forceRenderingOff = true;',
                'foreach (var renderer in '+key+')\n            {\n                renderer.forceRenderingOff = true;\n                renderer.enabled = false;\n            }')
s=s.replace('                group[i].forceRenderingOff = flags[i];','''            {
                group[i].forceRenderingOff = flags[i];
                group[i].enabled = visible[i];
            }''')
s=s.replace('            Keep("ground");','''            Keep("ground");
            // A colour-independent test for ghost equipment in the empty patch of sand.
            if (name == "mode.sunscar-1920-t496.png")
                for (int y = 290; y <= 370; y++)
                    for (int x = 220; x <= 380; x++)
                    {
                        var p = ground[600*y+x];
                        Assert.That(p.r > p.g && p.g > p.b && p.g - p.b >= 20, Is.True,
                            "Foreign surface on sand at " + x + "," + y);
                    }
            if (State.WindBarrierRemaining > 0)
                Barrier(output, name);''')
s=s.replace('    private void CompareExposure', '''    private void Barrier(string output, string name)
    {
        var skin = _outline.transform.parent.GetComponent<SkinnedMeshRenderer>();
        var centre = _game.Read<DervishEffectsView, Vector3>(_wind, "Feet", true) + Vector3.up * .91f;
        void Record(string key, Vector3[] vertices, Transform t)
        {
            float max = -1;
            int index = -1;
            for (int i = 0; i < vertices.Length; ++i)
            {
                var d = (t.TransformPoint(vertices[i]) - centre).sqrMagnitude;
                if (d > max)
                {
                    max = d;
                    index = i;
                }
            }
            System.IO.File.AppendAllText(System.IO.Path.Combine(output, "clearance.csv"),
                System.FormattableString.Invariant($"{name},{key},{vertices.Length},{index},{1.49f - Mathf.Sqrt(max):R}\\n"));
        }
        Mesh mesh = new();
        try
        {
            skin.BakeMesh(mesh, true);
            Record("skin", mesh.vertices, skin.transform);
            foreach (var fan in _pose.GetComponentsInChildren<MeshFilter>(true))
                if (fan.GetComponentsInParent<Transform>().Any(t => t.name is "WarFan.l" or "WarFan.r"))
                    Record(fan.name, fan.sharedMesh.vertices, fan.transform);
        }
        finally
        {
            Object.DestroyImmediate(mesh);
        }
    }

    private void CompareExposure''')
# Short diagnostic reaches exactly the same simulated clock and saves a few sentinels.
s=s.replace('        var origin = State.Time;\n        void Save', '''        var origin = State.Time;
        bool probe = System.Environment.GetEnvironmentVariable("DA08_LABEL").StartsWith("EffectsCheck");
        void Save''',1)
s=s.replace('for (int k = 0; k < 24; k++)','for (int k = 0; k < (probe ? 1 : 24); k++)')
s=s.replace('if (tick % 4 != 0 && tick != 234 && tick != 252)','if (probe && tick != 496 && tick != 500 || tick % 4 != 0 && tick != 234 && tick != 252)')
assert 'var origin = State.Time;\n        bool probe' in s
assert 'allowGPUDrivenRendering' in s and s.count('renderer.enabled = false;')==2
s=s.replace('    private void Barrier(', (src/'Isolated.inc').read_text()+'\n    private void Barrier(')
s=s.replace('            Keep("model");','            Keep("model");\n            Studio(output, name, body);')
dest.write_text(s,newline='\n')
