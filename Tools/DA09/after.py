from lane import *
import time
assert sys.argv[1] in ('D13Play','DA09Play')
name=sys.argv[1]
assert (out/(name+'.json')).exists()
while (lane/'Temp/UnityLockfile').exists():
    time.sleep(8)
time.sleep(5)
assert int(ET.parse(out/(name+'.xml')).getroot().get('total'))>=190
ready()
