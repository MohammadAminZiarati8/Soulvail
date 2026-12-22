"""Repeat only the missing D13 results canvas in the unlocked lane."""
from candidate import *
ready()
paths=members(stage.old/'DA04-Candidate.zip')|members(stage.prior/'B-staging.zip')|members(prior/'B-staging.zip')|make('B')
camera=stage.art/'Tests/PlayMode/DA07PlayTests.cs'
backup={p:(lane/p).read_bytes() for p in [*paths,camera]}
baseline=json.loads((out/'live.json').read_text())
assert all(sha(root/p)==baseline[p.as_posix()] for p in paths)
assert all((lane/p).resolve().is_relative_to(lane) for p in backup)
assert all(v==backup[k] for k,v in paths.items())
try:
    for p in paths:shutil.copyfile(root/p,lane/p)
    s=backup[camera].decode()
    key='            var panel = results.GetComponentInParent<Canvas>()'
    assert s.count(key)==1
    s=s.replace(key,'''            if (!key.StartsWith("fall") || int.Parse(key.Substring(4)) < 204)
                yield break;
'''+key)
    (out/'Panel.cs').write_text(s,newline='\n')
    (lane/camera).write_text(s,newline='\n')
    stage.main('PlayMode','Panel','MotionReview')
finally:
    ready()
    for p,data in backup.items():(lane/p).write_bytes(data)
