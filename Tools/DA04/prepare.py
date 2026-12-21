"""Overlay only a disposable copy. Preserve model targets, remove nine leg position overrides."""
import json
import re
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[2]
lane = Path(sys.argv[1]).resolve()
assert lane != root and Path((lane/'DA04.marker').read_text().strip()).resolve()==root
out = root/'Builds/DA04'
build = out/sys.argv[2]
poses = json.loads((build/'poses.json').read_text())
rot = poses[0]['rotations']
ids = {}
for row in (out/'D13.ids').read_text().splitlines():
    if '/Dervish.fbx ' in row and ' Transform ' in row:
        ids[row.split() [2]] = row.rstrip().split('/')[-1]
pref = build/'Dervish.prefab'
data = pref.read_text()
counts = [0,0]
def modify(m):
    key,kind,axis = m.groups()
    if key=='-8679921383154817045':
        return m[0]
    name = ids[key]
    if kind=='Position':
        assert name.startswith(('hips','lowerleg','foot','ShinEnd','ThighEnd'))
        counts[0]+=1
        return ''
    assert name.startswith(('upperarm','lowerarm','hand.'))
    if name.startswith('hand.'):
        name='wrist'+name[-2:]
    target=next(k for k,v in ids.items() if v==name)
    counts[1]+=1
    return re.sub(r'value: [^\n]+','value: %.9g'%rot[name]['xyzw'.index(axis)],m[0].replace(key,target))
data = re.sub(r'    - target: \{fileID: (-?\d+), guid: 6ca7df9b974375b418dd00052dc91724, type: 3\}\n      propertyPath: m_Local(Position|Rotation)\.(.)\n      value: .*\n      objectReference: .*\n',modify,data)
assert counts==[27,24],counts
# Measured baked fall spans -2.3612 on X and Glide tops at 2.6712 on Y.
data=data.replace('m_AABB.m_Extent.x\n      value: 1.3000002','m_AABB.m_Extent.x\n      value: 2.42')
data=data.replace('m_AABB.m_Extent.y\n      value: 1.425','m_AABB.m_Extent.y\n      value: 1.49')
pref.write_text(data,newline='\n')
(lane/'Assets/_Project/Prefabs/Characters/Dervish.prefab').write_bytes(pref.read_bytes())
test = Path('Assets/_Project/Tests/Game/Art/DervishBodyTests.cs')
source = (root/test).read_text()
source = source.replace('Mathf.Abs(grip.up.y), Is.GreaterThan(0.85f)', 'Mathf.Abs(grip.up.y), Is.EqualTo(0.148f).Within(0.008f)')
source = source.replace('Is.GreaterThan(0.14f)','Is.EqualTo(2 * 0.13f * 0.5375f).Within(0.00001f)')
source = source.replace('Is.InRange(1.98f, 2.122f)','Is.EqualTo(2.0542f).Within(0.001f)')
source = source.replace('AtDervishLength','AtStockLength').replace("Generic clips key translations too. Preserve the prefab's leg lengths while sampling rotations.","Every stock path must bind directly, including translations.")
source = source[:source.index('        Vector3[] offsets')] + '''        foreach (Transform t in Asset(Model).transform.Find("Rig_Medium").GetComponentsInChildren<Transform>())
        {
            Assert.That(Vector3.Distance(Bone(hero, t.name).localPosition, t.localPosition), Is.LessThan(0.00001f), t.name);
        }

''' + source[source.index('        var skin',source.index('Vector3[] offsets')):]
source=source[:source.index('            for (int j = 0; j < joints.Length;')] + source[source.index('            skin.BakeMesh',source.index('stride.SampleAnimation')):]
source=source.replace('    private T Keep', '''    [Test]
    public void StockPivotProbe_RejectsMisalignment()
    {
        GameObject hero = Keep(Object.Instantiate(Asset(Prefab)));
        foreach (string side in new[] { ".l", ".r" })
        {
            Transform slot = Bone(hero, "handslot" + side);
            Transform fan = slot.Find("WarFan" + side);
            bool Centered() => Vector3.Distance(slot.position, fan.position) < 0.00001f;
            Assert.That(Centered(), Is.True);
            fan.localPosition += Vector3.up * 0.002f;
            Assert.That(Centered(), Is.False);
            foreach (var pair in new[] { ("ThighEnd", "lowerleg"), ("ShinEnd", "foot") })
            {
                Assert.That(Vector3.Distance(Bone(hero, pair.Item1 + side).position,
                    Bone(hero, pair.Item2 + side).position), Is.LessThan(0.00001f));
            }
        }
    }

    private T Keep''')
(lane/test).write_text(source,newline='\n')
with (out/'probe.tsv').open('w') as stream:
    for p in poses:
        for name,q in p['rotations'].items():
            print(p['name'],p['dy'],name,*q,file=stream)
