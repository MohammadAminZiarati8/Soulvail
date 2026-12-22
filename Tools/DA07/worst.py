from pathlib import Path
src=Path(__file__).resolve().parent
s=(src.parent/'DA06/worst.py').read_text()
key="out=tools.parent/'Builds/DA06'/('Live' if live else 'Unity')"
assert s.count(key)==1
s=s.replace('zoom=2.16','zoom=3.64').replace('1.38)),2.3','1.38)),3.82').replace('1.14)),3.16','1.14)),3.80')
import sys
if 'Fine' in sys.argv:
    exec(s.replace(key,"out=tools.parent/'Builds/DA07/Fine'"))
else:
    exec(s.replace(key,"out=tools.parent/'Builds/DA07/MotionBake'"))
