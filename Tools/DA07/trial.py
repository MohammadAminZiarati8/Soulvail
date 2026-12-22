"""Audit only in the DA07 lane. Retain all earlier runs."""
from candidate import *
ready()
assert sha(lane/anim)==sha(out/'B'/anim.name)
shutil.copyfile(out/'Trial'/anim.name,lane/anim)
stage.main('audit','Trial')
