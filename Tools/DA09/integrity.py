"""Verify main, live saves and all immutable inputs after the last batch job."""
from jobs import *

def audit():
    ready()
    assert not control() and not (lane/'DA09.marker').exists()
    assert (lane/'DA09.candidate').read_text()==head
    for path,payload in read('payload.json').items():
        assert read('before.json')[path]==payload['after'][0]
        if path not in testpaths:assert sha(root/path)==payload['after'][0]
    private=[]
    for p in (lane/'Assets').rglob('*.cs'):
        n=p.relative_to(lane)
        if (root/n).exists():
            assert sha(root/n)==sha(p),n
        else:
            assert p.read_bytes().startswith(b'#if DA09_PRIVATE') and p.read_text().rstrip().endswith('#endif'),n
            private.append(n.as_posix())
    for p in (root/'Assets').rglob('*.cs'):
        assert not re.search(rb'DA09_PRIVATE|DenseDA09|DA09_LABEL|DA09_OUT|DA09\.marker|Glide phases ',p.read_bytes()),p
    assert all(sha(root/n)==sha(lane/n)==h for n,h in read('candidate.json').items())
    assert all(sha(k)==v for k,v in inputs.items())
    lfs=Path(git('rev-parse','--git-path','lfs/objects').decode().strip())
    objects=[]
    for path,sides in read('payload.json').items():
        for side,(h,kind,*_) in sides.items():
            if kind!='LFS':continue
            p=lfs/h[:2]/h[2:4]/h
            assert sha(p)==h
            with zipfile.ZipFile(old/('D13-backup.zip' if side=='before' else 'DA08-final-staged.zip')) as z:
                assert digest(z.read(path))==h
            objects.append([path,side,h,p.exists()])
    assert len(objects)==10
    assert snapshot(root,['Library/PackageCache'])==read('cache.json')
    assert saves()==read('saves.json')
    before=read('before.json')
    after=snapshot(root,['Assets','Packages','ProjectSettings','art','Docs','Tools'])
    changed={k for k in before.keys()|after.keys() if before.get(k)!=after.get(k)}
    assert changed.issuperset(testpaths)
    docs=['Docs/plan/Dervish-'+n+'.md' for n in ('Implementation','DA09-Verification')]
    unexpected=[n for n in changed if n not in testpaths+docs and
                not n.startswith(('Tools/DA09/','art/Dervish/Review/DA09-'))]
    assert not unexpected,unexpected
    status=git('status','--porcelain','-uall').decode().splitlines()
    assert all(n[3:] in changed or n[3:].startswith('Tools/DA09/') for n in status),status
    assert git('diff','--cached','--name-only')==b''
    for doc in docs:
        p=root/doc
        broken=[]
        for uri in re.findall(r'\]\(([^)]+)\)',p.read_text(encoding='utf8')):
            path=uri.split('#')[0]
            if path and '://' not in path and not (p.parent/path).exists():broken.append(uri)
        print(doc,'missing targets',broken)
        assert not broken
    files=sorted(p for p in (root/'art/Dervish/Review').glob('DA09-*'))
    assert files and all(p.read_bytes().startswith(b'\x89PNG') for p in files)
    print(git('check-attr','filter','--',*[p.relative_to(root).as_posix() for p in files]).decode())
    git('diff','--check')
    data=dict(changed=sorted(changed),checked=len(after),saves=saves(),lfs=objects,privateGuards=sorted(private),
              packages=len(read('cache.json')),status=status)
    print(data['checked'],'files',data['packages'],'package files',len(changed),'changes')
    if (out/'integrity.json').exists():
        assert data==read('integrity.json')
        assert after==read('after.json')
    else:
        write('after.json',after)
        write('integrity.json',data)

if __name__=='__main__':audit()
