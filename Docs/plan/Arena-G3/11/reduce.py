"""Python 3. Run with output parent to pack Unity traces, or without to check the archive."""
import csv
import gzip
import io
import math
import statistics
import sys
import tarfile
from collections import Counter, defaultdict
from pathlib import Path

here = Path(__file__).resolve().parent
legacy = here.parents[1] / 'Arena-AR38-40'
folders = ['reference', 'new', 'refturn', 'turn', 'early', 'labentryturn', 'laborbit', 'labearlier']
raw = here / 'raw.tar.gz'
if len(sys.argv) > 1:
    parent = Path(sys.argv[1])
    buf = io.BytesIO()
    with tarfile.open(fileobj=buf, mode='w') as archive:
        for folder in folders:
            for path in sorted((parent / folder).iterdir()):
                if path.suffix in ('.csv', '.tsv'):
                    info = tarfile.TarInfo(folder + '/' + path.name)
                    data = path.read_text().encode()
                    info.size = len(data)
                    archive.addfile(info, io.BytesIO(data))
    raw.write_bytes(gzip.compress(buf.getvalue(), mtime=0))
with tarfile.open(raw) as archive:
    files = {f.name:archive.extractfile(f).read().decode() for f in archive if f.isfile()}


def rows(folder):
    return list(csv.DictReader(io.StringIO(files[folder + '/runs.csv'])))


def key(r):
    return r['style'], r['path'], r['seed'], int(r['wave'])


def save(name, table):
    buf = io.StringIO()
    out = csv.DictWriter(buf, list(table[0]), lineterminator='\n')
    out.writeheader()
    out.writerows(table)
    data = buf.getvalue().encode()
    if name.endswith('.gz'):
        data = gzip.compress(data, mtime=0)
    (here / name).write_bytes(data)


def summary(xs):
    xs = sorted(x for x in xs if x is not None)
    if not xs:
        return [0, None, None, None, None]
    return [len(xs), xs[0], statistics.median(xs), xs[math.ceil(.9 * len(xs)) - 1], xs[-1]]


def diff(x, y, relative=False):
    if x is None or y is None or relative and not x:
        return None
    return round((y - x) * (100 / abs(x) if relative else 1), 5)


def read_trace(folder, k):
    stem = '-'.join(k[:3])
    data = files[f'{folder}/{stem}.tsv'].splitlines()
    assert data[-1].startswith('0\t0\tdigest\t')
    return [(int(t), event, fields) for w, t, event, *fields in (s.split('\t') for s in data) if int(w) == k[3]]


def seconds(t):
    return None if t is None else t / 20


def describe(folder, row):
    k = key(row)
    events = read_trace(folder, k)
    tags = defaultdict(list)
    for t, tag, data in events:
        tags[tag].append((t, data))
    assert len(tags['start']) == len(tags['finish']) == len(tags['plan']) == 1
    entry = tags['start'][0][1]
    last, end = tags['finish'][0]
    plan = tags['plan'][0][1]
    assert plan[0] == row['card'] and plan[1] == row['planned'] and plan[2] == row['hash']
    assert last == round(float(row['seconds']) * 20) + (k[3] == 1)
    assert int(row['level']) - 1 == int(row['points']) + int(row['ranks'])
    assert int(row['bodies']) <= 18 and int(row['shots']) <= 32
    assert (row['clear'] == '1') == (end[0] == 'True')
    assert len(tags['refill']) == int(row['help'])
    if folder in ('reference', 'new'):
        assert not tags['stall']
    assert k[0] != 'normal' or not tags['refill']
    recipe = plan[7].split('|')
    assert len(recipe) == int(row['planned'])
    rules = tags['rules'][0][1] if tags['rules'] else None
    if rules and folder == 'new':
        assert rules[0] == 'arena.regular-movement'
    basic, actors, dead, warnings, assigned = [], [], {}, {}, set()
    for t, tag, z in events:
        if tag == 'warning' and z[1] == '0':
            warnings[z[0]] = t
        if tag == 'death':
            assert z[0] not in dead
            dead[z[0]] = t
        if tag != 'release':
            continue
        i, ordinal, enemy, elite, summon, parent, kind = z[:7]
        if ordinal != '0':
            assert ordinal not in assigned
            assigned.add(ordinal)
        child = int(ordinal) > len(recipe)
        if ordinal != '0' and not child:
            assert recipe[int(ordinal)-1].replace('boss.', 'enemy.').split(':')[1:3] == [enemy, elite]
        assert z[8] == z[9]
        if rules and summon == 'False':
            for j, factor in [(7, rules[5 if elite == 'True' else 2]), (10, rules[3]), (12, rules[4])]:
                assert math.isclose(float(z[j]) * float(factor), float(z[j+1]), abs_tol=.001), (k, z, rules)
        def for_id(name):
            return [(at, fields) for at, fields in tags[name] if fields[0] == i]
        def first(seq):
            return min((at for at, _ in seq), default=None)
        hits = [(at, h) for at, h in for_id('hit') if float(h[1]) > 0]
        death = first(for_id('death'))
        assert (death is not None) == bool(hits and hits[-1][1][3] == 'True')
        assert len(for_id('out')) == 1
        heal = sum(float(h[1]) for _, h in for_id('gain'))
        damage = sum(float(h[1]) for _, h in hits)
        if death is not None:
            assert abs(float(z[9]) + heal - damage) < .002, (k, i, heal, damage)
        steps = for_id('motion')[0][1]
        tells = for_id('tell') + for_id('arm') + for_id('cast') + for_id('mend')
        actions = [(at, p[1]) for at, p in for_id('phase') if p[1] in ('Strike', 'Bash', 'Dash', 'Land')]
        # A lethal bash can retire the entire registry before the post-tick poll.
        # These recipes have exactly one Mossguard whenever its damage route fires.
        if kind == 'Bulwark':
            for at, h in tags['hurt']:
                if 'BulwarkBehaviour.EnterBash' in h[7] and (at, 'Bash') not in actions:
                    assert at == last and end[0] == 'False' and h[3] == '0'
                    assert sum(body[6] == 'Bulwark' for _,body in tags['release']) == 1
                    actions.append((at, 'Bash'))
        actions += [(at, 'shot') for at, _ in for_id('shot')]
        actions += [(at, 'pulse') for at, _ in for_id('pulse')]
        actions += [(at, p[1]) for at, p in for_id('action')]
        for at, p in for_id('mend'):
            until = min([u for u, _ in for_id('endMend') if u >= at] or [last])
            gains = [u for u, h in tags['gain'] if at <= u <= until and h[0] == p[1]]
            if gains:
                actions.append((min(gains), 'mend'))
        actions.sort()
        act = first(actions)
        assert not actions or act >= t and (death is None or act <= death)
        is_basic = enemy in ('enemy.frog', 'enemy.scorpion')
        if is_basic and death is not None:
            basic.append((death, len(hits)))
        ending = 'kill' if death is not None else 'cleanup' if int(row['clear']) else 'censored'
        executed = any('EnemySystem.Execute/' in h[-1] for _, h in hits)
        actors.append(dict(version=folder, policy=k[0], path=k[1], seed=k[2], wave=k[3], id=i,
                           ordinal=ordinal, enemy=enemy, elite=int(elite == 'True'), split=int(child),
                           native=int(summon == 'True'), warning=seconds(warnings.get(ordinal)),
                           release=seconds(t), tell=seconds(first(tells)), first=seconds(act),
                           action=actions[0][1] if actions else 'skipped' if tells else 'none',
                           latency=seconds(act-t) if actions else None, count=len(actions),
                           death=seconds(death), ending=ending, authored=float(z[7]), hp=float(z[8]), applied=round(damage, 5),
                           heal=round(heal, 5), hits=len(hits), blocked=sum(h[4]=='True' for _, h in for_id('hit')),
                           execute=int(executed), basic=int(is_basic),
                           one=int(ending=='kill' and len(hits)==1 and not executed),
                           distance=float(steps[2]), baseSpeed=float(z[12]), speed=float(z[13]),
                           minSpeed=float(steps[3]), maxSpeed=float(steps[4]),
                           haste=seconds(int(steps[5])), slow=seconds(int(steps[6])),
                           held=seconds(int(steps[7])), guard=seconds(int(steps[8])), targeted=seconds(int(steps[9])),
                           alone=seconds(int(steps[10])), approach=seconds(int(steps[11])-t) if int(steps[11]) else None))
    assert sorted(n for _, n in basic) == sorted(int(v) for v in row['hitList'].split('|') if v)
    assert len(dead) == sum(a['ending']=='kill' for a in actors)
    incoming = [(t, float(h[0])) for t, h in tags['hurt'] if float(h[0]) > 0]
    hurt = sum(v for _, v in incoming)
    assert abs(hurt - float(row['hurt'])) < .006
    refill = sum(float(h[1])-float(h[0]) for _, h in tags['refill'])
    sustain = float(end[1])-float(entry[1])+hurt-float(end[2])+float(entry[2])-refill-float(row['heal'])
    assert sustain >= -.01, (k, sustain)
    first_act = min((a['first'] for a in actors if a['first'] is not None), default=None)
    metrics = {h:float(row[h]) for h in ('clear seconds elapsed level points ranks pre post heal hurt attacks casts '
               'still travel empty immune bodies shots basicKills basicHits support tells firstHit firstDeath '
               'xp help planned release lastHit marks guards').split()}
    metrics.update(cost=int(entry[0]), budget=int(rules[1]) if rules else None, startHP=float(entry[1]),
                   startMax=float(entry[2]), endMax=float(end[2]), entryLevel=int(entry[3]),
                   entryBank=int(entry[4]), purchased=int(entry[5]), active=seconds(last),
                   recovery=round(float(row['elapsed'])-float(entry[8])-seconds(last), 2),
                   finishHP=float(end[1]), lowPct=100*float(end[3]), heroImmune=seconds(int(end[4])),
                   emptyAfter=seconds(int(end[5])), lastAlone=seconds(int(end[6])),
                   sustain=max(0, round(sustain, 3)), refill=refill, startTime=float(entry[8]),
                   full=round(float(row['elapsed'])-float(entry[8]), 2), move=seconds(last)-float(row['still']),
                   before=sum(v for t, v in incoming if first_act is None or seconds(t)<first_act),
                   firstAction=first_act, firstLoss=seconds(incoming[0][0]) if incoming else None,
                   enemyShots=sum(h[0]!='0' for _, h in tags['shot']), pulses=len(tags['pulse']), mends=len(tags['mend']),
                   released=len(actors), killed=len(dead), acted=sum(a['count']>0 for a in actors),
                   actions=sum(a['count'] for a in actors), skipped=sum(a['action']=='skipped' for a in actors),
                   cleanup=sum(a['ending']=='cleanup' for a in actors),
                   censored=sum(a['ending']=='censored' for a in actors),
                   beforeAct=sum(a['ending']=='kill' and not a['count'] for a in actors),
                   one=sum(a['one'] for a in actors), basicOne=sum(a['one'] for a in actors if a['basic']),
                   elite=sum(a['elite'] for a in actors), split=sum(a['split'] for a in actors),
                   timeout=int(not int(row['clear']) and end[-1]=='True'))
    for field in ('applied', 'heal', 'blocked', 'guard', 'haste', 'slow', 'held'):
        metrics['enemy'+field.title()] = sum(a[field] for a in actors)
    metrics['after'] = hurt - metrics['before']
    for name, num, den in [('onePct','one','killed'), ('basicOnePct','basicOne','basicKills'),
                           ('diedPct','beforeAct','killed'), ('actedPct','acted','released')]:
        metrics[name] = 100 * metrics[num] / metrics[den] if metrics[den] else None
    for field in ('latency', 'approach', 'hits'):
        values = [a[field] for a in actors if field!='hits' or a['basic'] and a['ending']=='kill']
        for suffix, value in zip(['N','Min','Median','P90','Max'], summary(values)):
            metrics[field+suffix] = value
    return {h:round(v,5) if v is not None else None for h,v in metrics.items()}, actors, entry, plan, end[8:13]


def control(name):
    with gzip.open(legacy / (name+'.csv.gz'), 'rt') as f:
        return {key(r):r for r in csv.DictReader(f) if r['style'] in ('normal','lab-normal')}


after, switched = control('after'), control('switch')
data, actors = {}, []
for folder in folders[:2]:
    samples = data[folder] = {}
    for r in rows(folder):
        k = key(r)
        assert k not in samples and k[2] in ('1','7')
        if folder == 'reference' and k[0] in ('normal', 'lab-normal'):
            assert after[k] == r
            if k[0] == 'normal':
                assert switched[k] == r
        samples[k] = describe(folder, r)
        actors.extend(samples[k][1])
    assert set(k[:3] for k in samples) == {
        (style, path, seed) for path in ('axe-master','bladedancer','ranger.marksman')
        for seed in ('1','7') for style in ('normal','lab-entry','lab-normal','lab-cap')
        if style != 'lab-cap' or seed == '1'}
    for (style,path,seed,w), (m,_,entry,_,_) in samples.items():
        if style != 'normal':
            assert w == {'lab-entry':11, 'lab-normal':13, 'lab-cap':51}[style]
        elif w > 1:
            prev = samples[style,path,seed,w-1][0]
            assert prev['clear'] and abs(prev['finishHP']-m['startHP']) < .001
            assert abs(m['startTime']-prev['elapsed']-(6 if (w-1)%5==0 else 2.5)) < .001
    assert all(v[0]['timeout']==0 for v in samples.values())

old, new = data.values()
assert len(old) == 97 and len(new) == 96
assert old.keys() - new.keys() == {('normal','axe-master','1',13)}
paired = []
for k in sorted(old):
    a = old[k]
    b = new.get(k)
    if b:
        assert a[3] == b[3]
        if k[0] != 'normal' or k[3] <= 6:
            assert a[2] == b[2]
        if k[3] <= 5:
            assert a[0] == b[0]
        if a[0]['clear'] == b[0]['clear']:
            assert a[4] == b[4]
    for h, x in a[0].items():
        y = b[0][h] if b else None
        paired.append(dict(policy=k[0],path=k[1],seed=k[2],wave=k[3],objective=a[3][0],
                           sameEntry=int(a[2]==b[2]) if b else None,metric=h,
                           reference=x, current=y, delta=diff(x,y), relativePercent=diff(x,y,True)))
save('encounters.csv.gz', paired)
save('bodies.csv.gz', actors)

# One line per draw, with the full ordered recipe in the archive.
index = []
for seed in ('1','7'):
    for wave in list(range(6,15)) + ([51] if seed=='1' else []):
        matching = [v for k,v in new.items() if k[2:]==(seed,wave)]
        m,_,_,plan,_ = matching[0]
        assert all(v[3] == plan for v in matching)
        amounts = Counter()
        for item in plan[-1].split('|'):
            _,name,elite,_,role,*_ = item.split(':')
            amounts[name.split('.')[-1]+('*' if elite=='True' else '')+('!' if role=='Marked' else '')] += 1
        index.append(dict(seed=seed,wave=wave,card=plan[0],planned=plan[1],cost=m['cost'],
                          budget=m['budget'], spawn=plan[2],
                          recipe=' | '.join(f'{n} {name}' for name,n in amounts.items())))
save('draws.csv',index)

# Every row is an encounter, except explicitly pooled body distributions.
dist = []
for group in ('regular','cleared','W6-9','W11-14','completed','W10','lab-entry','lab-normal','lab-cap'):
    for path in sorted({k[1] for k in old}):
        def include(k, m):
            if k[1] != path:
                return False
            if group.startswith('lab'):
                return k[0] == group
            if k[0]!='normal' or k[3]<6:
                return False
            if group=='W10':
                return k[3]==10
            return k[3]!=10 and {'regular':True, 'cleared':m['clear'], 'W6-9':k[3]<10,
                'W11-14':k[3]>10, 'completed':m['purchased']==29}[group]
        stats = []
        for samples in (old,new):
            x = defaultdict(list)
            for k,(m,b,*_) in samples.items():
                if not include(k,m):
                    continue
                for field,v in m.items():
                    x[field].append(v)
                for actor in b:
                    for field in ('latency','approach','distance'):
                        x['body.'+field].append(actor[field])
                    if actor['ending']=='kill':
                        x['body.hits'].append(actor['hits'])
                        if actor['basic']:
                            x['basic.hits'].append(actor['hits'])
                            x[actor['enemy']+'.hits'].append(actor['hits'])
            stats.append(x)
        for field in sorted(set(stats[0]) | set(stats[1])):
            left,right = [summary(x[field]) for x in stats]
            d = dict(group=group,path=path,metric=field)
            for version,values in zip(('ref','now'),(left,right)):
                d.update(zip([version+s for s in ('N','Min','Median','P90','Max')], values))
            d.update(medianDelta=diff(left[2],right[2]),medianPct=diff(left[2],right[2],True),
                     p90Delta=diff(left[3],right[3]))
            dist.append(d)
save('distributions.csv.gz',dist)
for folder,count in zip(folders[2:],(18,27,18,1,1,1)):
    reference = {key(r):r for r in rows('reference' if folder=='refturn' else 'new')}
    trials = rows(folder)
    assert len(trials)==count
    for r in trials:
        k = key(r)
        arm = 'normal' if k[0].startswith('step') else k[0]
        base = reference[(arm,*k[1:])]
        assert all(r[h]==base[h] for h in ('hash','planned','card','first','ranks'))
        if k[0]=='step8':
            assert dict(r,style='normal') == base
        elif arm!='normal':
            assert describe(folder,r)[2:4] == new[k][2:4]
print('Checked 42 primary jobs, 193 wave rows,',len(actors),'bodies and 66 walk controls.')
