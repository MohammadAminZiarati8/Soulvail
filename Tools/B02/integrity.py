"""Source and staging checks. Existing LFS inputs must resolve without a download."""
from lane import *
import re

def git(*args):
    return subprocess.check_output(['git',*args]).decode().strip()

def inputs():
    assert git('rev-parse','HEAD')=='d58be80ad35014c1d58ef9b47055766bc5e5d604'
    rows={}
    base=root/'Assets/_Project'
    files=[base/'Art/Characters/Dervish/Dervish.fbx',base/'Art/Characters/Dervish/WarFan.fbx',
           base/'Animation/Clips/A_Dervish.fbx',base/'Art/UI/Heroes/Portrait_Dervish.png',
           base/'Art/Characters/Textures/T_Dervish_Albedo.png',
           root/'Assets/ThirdParty/KayKit/Adventurers/Characters/Ranger.fbx']
    files+=list((root/'art/Dervish/Concept').glob('*Bladedancer*.png'))
    for p in files:
        name=p.relative_to(root).as_posix()
        h=sha(p)
        pointer=git('cat-file','blob','HEAD:'+name)
        assert f'oid sha256:{h}\nsize {p.stat().st_size}' in pointer,name
        blob=root/'.git/lfs/objects'/h[:2]/h[2:4]/h
        assert sha(blob)==h
        rows[name]=h
    print('resolved LFS sources',len(rows))
    for p in [root/'Tools/Blender'/s for s in ['dervish.py','dervish_review.py','dervish_bind.py','enemy_atlas.py']]+[
        base/'Animation/Controllers/AC_Dervish.controller',base/'Data/Characters/Dervish.asset',
        root/'Builds/DA08/IntegratedHarness.zip',prior/'DA09Edit.xml',prior/'DA09Play.xml',
        prior/'First.bones',prior/'negative.csv',prior/'Results/warnings.csv']+list((base/'Animation/Masks').glob('*Dervish*.mask')):
        rows[p.relative_to(root).as_posix()]=sha(p)
    for p in (prior/'StudioDA09',prior/'StudioD13'):
        for file in p.glob('*.png'):
            rows[file.relative_to(root).as_posix()]=sha(file)
    write('inputs.json',rows)

def verify():
    ready()
    for n,h in read('inputs.json').items():
        assert sha(root/n)==h,n
    assert sha(root/'Builds/DA08/DA08-Complete.zip')=='63a63cff83573b38f852241729e21c20960eb74ed9fc7e6af46d1ab5315b6968'
    for name in ['FrameData','DA09-Review']:
        assert sha(prior/(name+'.zip'))==(prior/(name+'.sha256')).read_text().split()[0]
    for category in ['Packages','ProjectSettings']:
        assert not git('status','--porcelain','--',category)
    assert not git('diff','--check')
    assert not git('diff','--cached','--name-only')
    changed=git('diff','--name-only','--','Assets').splitlines()
    new=git('ls-files','--others','--exclude-standard','--','Assets').splitlines()
    for n in changed+new:
        p=root/n
        assert sha(p)==sha(lane/n),n
        if n.endswith(('.png','.fbx')):
            assert git('check-attr','filter','--',n).endswith('filter: lfs')
            assert sha(p)==sha(out/'RigE'/p.name)==sha(out/'RigF'/p.name)
    files=[n for n in changed+new if n.endswith('.cs')]
    subprocess.run(['dotnet','format','whitespace','--folder','--verify-no-changes','--include',*files],check=True)
    for file in (root/'Assets/_Project').rglob('*'):
        if file.is_file():
            assert sha(file)==sha(lane/file.relative_to(root)),file
    assert not [file for file in assets.rglob('*.cs') if not (root/file.relative_to(lane)).exists()]
    for p in (out/'RigE').glob('*'):
        assert sha(p)==sha(out/'RigF'/p.name)
    write('runtime.json',{n:sha(root/n) for n in changed+new})
    print('matched tested assets',len(new+changed),'formatted',len(files),'saves',saves()==read('saves.json'))

if __name__=='__main__':
    if sys.argv[1]=='inputs':inputs()
    elif sys.argv[1]=='verify':verify()
