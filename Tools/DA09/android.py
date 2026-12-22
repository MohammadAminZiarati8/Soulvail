"""Use the project's ARM64 development entry point in the guarded isolated copy only."""
from jobs import *

check()
assert not control() and not (lane/'DA09.marker').exists()
assert all(sha(root/n)==sha(lane/n)==h for n,h in read('candidate.json').items())
for p in (lane/'Assets').rglob('*.cs'):
    if not (root/p.relative_to(lane)).exists():assert p.read_text().startswith('#if DA09_PRIVATE')
label=sys.argv[1]
assert label.isalnum() and label.startswith('Android')
space(label,3200)
apk=lane/'Builds/Android/Soulvail-dev.apk'
assert apk.resolve()==apk and not apk.exists()
destination=out/'Soulvail-DA09-dev.apk'
log=out/(label+'.log')
assert not log.exists() and not destination.exists()
args=[str(unity),'-batchmode','-forgetProjectPath','-quit','-projectPath',str(lane),
      '-buildTarget','Android','-executeMethod','Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk',
      '-logFile',str(log)]
env={k:v for k,v in os.environ.items() if not k.startswith(('DA0','SOULVAIL_CAPTURE'))}
write(label+'.json',dict(start=utc().isoformat(),args=args))
rc=subprocess.call(args,env=env,creationflags=subprocess.CREATE_NO_WINDOW)
ready()
space(label+'End',100)
assert rc==0 and apk.exists() and '[AndroidBuild] Development APK' in log.read_text(encoding='utf8',errors='replace')
with zipfile.ZipFile(apk) as z:
    assert z.testzip() is None
    assert {'AndroidManifest.xml','classes.dex','lib/arm64-v8a/libil2cpp.so'}<=set(z.namelist())
    assert all(n.startswith('lib/arm64-v8a/') for n in z.namelist() if n.startswith('lib/'))
apk.rename(destination)
with destination.with_suffix('.sha256').open('x') as f:
    print(sha(destination)+'  '+destination.name,file=f)
print(destination,sha(destination),flush=True)
