"""Blender 4.1 factory startup. Only the approved DA05/Sixteen experiment."""
import sys,math
from pathlib import Path
src=Path(__file__).resolve().parent
sys.dont_write_bytecode=True
sys.path[:0]=[str(src),str(src.parent/'Blender')]
def bearings():
    for k in range(1,16,2):
        angle=22.5*k
        a=math.radians(angle)
        yield f'Run Bearing {int(10*angle):04}',angle,math.sin(a),math.cos(a),5100500000000000000+k
if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    assert args in (['sixteen','A'],['sixteen','B'])
    import motion
    motion.DEST=motion.DEST/'Sixteen'
    for name,yaw,x,z,_ in bearings():
        motion.DIRECTIONS[name]=(-x,z)
        motion.TAKES[name]=36
    motion.generate(args[1])
