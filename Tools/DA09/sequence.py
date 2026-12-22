from lane import *
def step(*args):
    print(utc(),args,flush=True)
    subprocess.run([sys.executable,'-B',src/args[0],*args[1:]],check=True)
if __name__=='__main__':
    ready()
    for part in sys.argv[1:]:
        if part=='control':
            step('jobs.py','D13','on','audit','second','studio','margin','menu','line','clean','ranks','off')
        elif part=='repeat':
            step('profile_run.py','D13','Single')
            step('jobs.py','D13','Visual','Campaign')
        elif part=='switch':
            step('jobs.py','D13','candidate')
        elif part=='ordinary':
            step('jobs.py','DA09','Edit','Focus','Resume','Store','Play')
        elif part=='candidate':
            step('jobs.py','DA09','profile','on','audit','second','studio','margin','bake','menu','replay','live')
        elif part=='captures':
            step('jobs.py','DA09','line','clean','ranks','off')
        elif part=='focus':
            step('jobs.py','DA09','Visual','Campaign')
        elif part=='geometry':
            step('geometry.py','imports','geometry')
        else:
            raise ValueError(part)
