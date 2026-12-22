from lane import *
from sequence import step
import time
if __name__=='__main__':
    while not (out/'D13Parked.txt').exists():
        time.sleep(10)
    ready()
    for name,count in [('EffectsCleanD13',12),('EffectsLineD13',6),('EffectsRanksD13',6),('MenuD13',12)]:
        assert int(ET.parse(out/(name+'.xml')).getroot().get('passed'))==count,name
    step('sequence.py','repeat','switch','ordinary','candidate','captures','focus','geometry')
