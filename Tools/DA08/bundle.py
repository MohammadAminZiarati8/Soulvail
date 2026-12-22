"""Verify the exact opt-in candidate and reversible backup. Never promote anything."""
from review import root, old, src, assets, lane, marker, out, sha, saves, space
import zipfile,json,hashlib,subprocess

assert marker.read_text()==str(root) and saves()==json.loads((out/'save-hashes.json').read_text())
assert subprocess.check_output(['git','rev-parse','HEAD']).decode().startswith('faf6c4f9')
space(.18)
snapshot=json.loads((out/'before.json').read_text())
paths=set(json.loads((out/'overlay.json').read_text()))
paths.update('Assets/_Project/'+n for n in (
    'Game/Presentation/CharacterPreview.cs','Game/Presentation/HeroesTabPresenter.cs',
    'Game/Views/DervishEffectsView.cs','Art/UI/Heroes/Portrait_Dervish.png',
    'Tests/PlayMode/DervishVisualTests.cs','Tests/Game/Presentation/CharacterPreviewTests.cs'))
assert len(paths)==23
paths.update(n+'.meta' for n in list(paths) if not n.endswith('.meta'))
records={}
for n in sorted(paths):
    assert (lane/n).resolve().is_relative_to(assets)
    before=sha(root/n)
    assert before==snapshot[n]
    after=sha(lane/n)
    if n.endswith('.cs'):
        code=(lane/n).read_text()
        assert all(w not in code for w in ('DA05_OUT','DA06_OUT','DA08_OUT','DA06.marker','DA08.marker'))
    if n.endswith('.meta'):
        guid=lambda p:next(line for line in p.read_text().splitlines() if line.startswith('guid: '))
        assert guid(root/n)==guid(lane/n)
    records[n]=dict(before=before,after=after,action='replace' if before!=after else 'preserve')
for tag,folder,field in [('D13-backup',root,'before'),('DA08-staged',lane,'after')]:
    p=out/(tag+'.zip')
    if not p.exists():
        with zipfile.ZipFile(p,'x',zipfile.ZIP_DEFLATED) as z:
            for n in records:
                z.write(folder/n,n)
    with zipfile.ZipFile(p) as z:
        assert sorted(z.namelist())==sorted(records)
        for n,r in records.items():
            assert hashlib.sha256(z.read(n)).hexdigest()==r[field]
    print(tag,len(records),sha(p),p.stat().st_size)
rollback=dict(promoted=False,base='faf6c4f9',additions=[],files=records,
              guard='Restore only replaced bytes that still match after. Stop on any concurrent drift.',
              backup=sha(out/'D13-backup.zip'),staged=sha(out/'DA08-staged.zip'))
(out/'rollback.json').write_text(json.dumps(rollback,indent=2))
print('Replacements',sum(v['action']=='replace' for v in records.values()))
