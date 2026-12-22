"""Run DA04 triangle tests via the pinned DA06 streaming adapter in DA07."""
import lane,sys
from lane import src,out
assert sys.argv[1] in ('Unity','Study','Live','Stops','Seven','Flight','Refine','FinalBake','MotionBake','Fine','Ground','Negative')
s=(src.parent/'DA06/geometry.py').read_text().replace("'Live','Stops'","'Live','Stops','Seven','Flight','Refine','FinalBake','MotionBake','Fine','Ground','Negative'")
s=s.replace("'Study','Transitions'", "'Study','Transitions','Negative'")
s=s.replace("exec(compile(", """code=code.replace("boot[heel,1].min(),boot[~heel,1].min()", "boot[heel,1].min(initial=99),boot[~heel,1].min(initial=99)")
exec(compile(""")
exec(s)
