"""Verify final staged and integrated effects captures while the next Unity job runs."""
from cameras import out
from pathlib import Path
import sys,csv,subprocess
import xml.etree.ElementTree as ET
import datetime
assert __debug__ and out.resolve()==out
src=Path(__file__).parent
def check(tag):
    data=ET.parse(out/(tag+'.xml')).getroot()
    assert data.get('total')==data.get('passed')
    assert datetime.datetime.fromisoformat(data.get('start-time'))>datetime.datetime.fromisoformat((out/(tag+'.utc')).read_text())
def submit(file,*args):
    subprocess.run([sys.executable,'-B',src/file,*args],check=True)
if sys.argv[1]=='Final':
    views=['EffectsCleanD13','EffectsCleanDA07','EffectsFixed']
    lines=['D13','DA07','Fixed']
    for tag in views:
        check(tag)
        if not (out/tag/'impact.csv').is_file():
            submit('paired.py',tag)
    for tag in lines:
        check('EffectsLine'+tag)
    submit('playback.py','lineup',*lines)
    submit('sheets.py','compare',*views)
elif sys.argv[1]=='Integrated':
    views=['EffectsFixed','EffectsIntegrated']
    for tag in ['EffectsIntegrated','EffectsLineIntegrated','EffectsRanksIntegrated']:
        check(tag)
    submit('paired.py','EffectsIntegrated')
    submit('rankreview.py','EffectsRanksFinal','EffectsRanksIntegrated')
    submit('observations.py','gallery','EffectsFixed','EffectsIntegrated')
    submit('observations.py','gallery','EffectsRanksFinal','EffectsRanksIntegrated')
    submit('playback.py','lineup','D13','DA07','Fixed','Integrated')
else:
    raise ValueError()
submit('paired.py','compare',*views)
submit('observations.py','study',*views)
