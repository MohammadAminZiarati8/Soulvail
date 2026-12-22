"""Repeat V1–V7 on a byte-for-byte integrated copy after the authorized exchange."""
from cycle import root,out,lane,src,marker,check,sha,space,restore
from rounds import submit,views,suites,capture,imports
import os,json,subprocess,sys
assert __debug__ and sys.argv[1:]==['Integrated'] and marker.read_text()==str(root)
status=json.loads((out/'integration.json').read_text())
assert status['promoted'] and not status['conflicts']
restore()
m=check('Integrated')
space(1.7)
# Use the live revision as source. Require an exact snapshot before and after the
# refresh, without mixing in additional working changes or disposable fixtures.
for n,r in m['files'].items():
    assert sha(root/n)==sha(lane/n)==r['after']
    if r['action']=='replace':
        (lane/n).write_bytes((root/n).read_bytes())
check('Integrated')
for tag in ('A','B','roundtrip'):
    space(.65)
    log=out/('Rebuilt-'+tag+'.log')
    with log.open('xb') as f:
        subprocess.run(['C:/Program Files/Blender Foundation/Blender 4.1/blender.exe',
                        '--background','--factory-startup','--python-exit-code','1',
                        '--python',src/'rebuild.py','--',tag,'Integrated'],
                        creationflags=subprocess.CREATE_NO_WINDOW,env=dict(os.environ,PYTHONHASHSEED='0'),
                        stdout=f,stderr=subprocess.STDOUT,check=True)
    print(tag,'done',flush=True)
views('Integrated')
submit('observations.py','views','Integrated')
imports('Integrated')
submit('repeat.py')
capture('Integrated')
suites('Integrated')
submit('survey.py','Integrated')
