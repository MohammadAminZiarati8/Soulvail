"""Aggregate runs from ArenaFlowTests.Balance. Standard library only, Python 3."""
import collections
import csv
import gzip
import math
import pathlib
import random
import statistics
import sys

root = pathlib.Path(__file__).parent
columns = ['n', 'min', 'p50', 'p90', 'max']


def summary(values):
    xs = sorted(values)
    if not xs:
        return [0, '', '', '', '']
    return [len(xs), *(round(x, 2) for x in
            (xs[0], statistics.median(xs), xs[math.ceil(.9 * len(xs)) - 1], xs[-1]))]


def save(file, header, rows):
    with (root / file).open('w', newline='') as stream:
        writer = csv.writer(stream, lineterminator='\n')
        writer.writerow(header)
        writer.writerows(rows)


def expected(w, bosses):
    # Independent reference, accounting for completed pairs and a last partial pair.
    return (5, 6, 8, 9, 10)[min(4, (w - 1) // 5)], (25, 30, 35, 40, 45, 50)[min(5, (w - 1) // 5)] * bosses


def read(label):
    src = root / (label + '.csv.gz')
    runs = collections.defaultdict(list)
    with gzip.open(src, 'rt') as stream:
        for row in csv.DictReader(stream):
            r = {k: v if k in ('style', 'path', 'card', 'first', 'hitList', 'hash') else float(v)
                 for k, v in row.items()}
            key = r['style'], r['path'], int(r['seed'])
            runs[key].append(r)
    for (style, path, seed), rows in runs.items():
        lab = style.startswith('lab')
        if lab:
            assert len(rows) == 24
        due, kills = (126, 2) if lab else (0, 0)
        for i, r in enumerate(rows):
            assert r['wave'] == (13 if lab else 1) + i
            assert r['bodies'] <= 18 and r['shots'] <= 32
            assert r['points'] + r['ranks'] == r['level'] - 1 <= 29
            if lab:
                assert r['ranks'] == 29
            if not lab:
                clear, boss = expected(int(r['wave']), r['bosses'] - kills)
                due += clear * r['clear'] + boss
                assert due == r['base'], (key, r)
                kills = r['bosses']
    return runs


def scenario(rows, w, fixed=6, factor=1):
    # Include only tree visits before the chosen exit. A dead player has no last shop.
    r = rows[min(len(rows), w) - 1]
    bought = [a for a, b in zip(rows, rows[1:]) if a['wave'] < w and b['ranks'] > a['ranks']]
    tree = 1.5 * len(bought) + 1.25 * r['ranks'] + (5 if r['ranks'] > 9 else 0)
    return r['base'], r['elapsed'] + tree * factor + fixed, int(r['wave'] == w and r['clear']), tree


def rate(starts):
    return sum(a[0] for a in starts) * 60 / sum(a[1] for a in starts)


def bootstrap(by_seed):
    # Resample whole seed clusters, retaining all paths and stops together.
    rng = random.Random(3840)
    series = [[] for _ in range(7)]
    sums = [[(sum(x[0] for x in stop), sum(x[1] for x in stop)) for stop in sample]
            for sample in by_seed]
    for _ in range(4000):
        resample = rng.choices(sums, k=len(sums))
        rates = [rate(stop) for stop in zip(*resample)]
        for col, value in zip(series, rates + [100 * (rates[i + 1] / rates[i] - 1)
                                              for i in range(3)]):
            col.append(value)
    return [(round(sorted(col)[99], 2), round(sorted(col)[3899], 2)) for col in series]


def paired(a, b):
    # Compare medians on common clears. Cluster on seed for build siblings.
    rng = random.Random(3840)
    paths = sorted({k[1] for k in a})
    seeds = sorted({k[2] for k in a})
    samples = [rng.choices(seeds, k=len(seeds)) for _ in range(4000)]
    rows = []
    for name in ('path', 'boss5', 'entry10', 'level30', 'hp5', 'hp10', 'reached'):
        def measure(t):
            if name == 'reached':
                return t[-1]['wave']
            if name == 'entry10':
                return t[8]['elapsed'] + 2.5 + scenario(t, 10)[3] if len(t) >= 10 else None
            w = dict(path=4, boss5=5, level30=12, hp5=5, hp10=10)[name]
            if len(t) < w or not t[w-1]['clear']:
                return None
            return t[w-1]['pre'] if name.startswith('hp') else scenario(t, w, 0)[1]

        clusters = collections.defaultdict(list)
        for s in seeds:
            for path in paths:
                key = ('normal', path, s)
                before, after = measure(a[key]), measure(b[key])
                if before is not None and after is not None:
                    clusters[s].append(after - before)
        changes = [v for s in seeds for v in clusters[s]]
        medians = sorted(statistics.median(v for s in sample for v in clusters[s]) for sample in samples)
        rows.append([name, *summary(changes), round(medians[99], 2), round(medians[3899], 2)])
    save('paired.csv', ['metric', *columns, 'medianLow', 'medianHigh'], rows)


def report(labels):
    stats, farms, xp, detail = [], [], [], []
    for label in labels:
        runs = read(label)
        paths = sorted({k[1] for k in runs})
        seeds = sorted({k[2] for k in runs})
        styles = sorted({k[0] for k in runs})
        assert len(paths) == 7 and len(seeds) >= 12
        if label == 'after':
            save('deaths.csv', ['path', 'seed', 'wave', 'seconds', 'card', 'damage', 'lastHit', 'shots', 'bodies'],
                 [[k, s, int(r['wave']), r['seconds'], r['card'], r['hurt'], r['lastHit'], int(r['shots']), int(r['bodies'])]
                  for k in paths for s in seeds for r in runs['normal', k, s][-1:]
                  if not r['clear'] and r['wave'] >= 15])
        for style in styles:
            for s in seeds:
                groups = collections.defaultdict(set)
                for k in paths:
                    for r in runs[style, k, s]:
                        groups[r['wave']].add((r['card'], r['hash'], r['planned'], r['first']))
                assert max(map(len, groups.values())) == 1
        for style in styles:
            for path in ['all', *paths]:
                keys = paths if path == 'all' else [path]
                trials = [runs[style, k, s] for s in seeds for k in keys]
                assert all(trials)
                rows = [r for t in trials for r in t]
                prefix = [label, style, path]

                def add(metric, xs):
                    # Keep full pooled distributions and the per-path decision points.
                    if path == 'all' or style == 'normal' and metric in (
                            'reached', 'w4-paced', 'w5-paced', 'w10-entry', 'w12-paced', 'w5-pre', 'w10-pre') or (
                            style.startswith('lab') and metric in ('basic-hits', 'regular-seconds',
                            'Boss-seconds', 'DoubleBoss-seconds', 'regular-damage')):
                        stats.append(prefix + [metric] + summary(xs))

                if style.startswith('lab'):
                    for name, group in [('regular', [r for r in rows if 'Boss' not in r['card']]),
                                        *((c, [r for r in rows if r['card'] == c])
                                          for c in sorted({r['card'] for r in rows}))]:
                        clean = [r for r in group if not r['help'] and r['clear']]
                        add(name + '-seconds', [r['seconds'] for r in group])
                        add(name + '-clean-seconds', [r['seconds'] for r in clean])
                        add(name + '-damage', [r['hurt'] for r in group])
                        add(name + '-immune', [r['immune'] for r in group])
                    add('basic-hits', [int(x) for r in rows for x in r['hitList'].split('|') if x])
                    add('help-or-timeout', [int(r['help'] > 0 or not r['clear']) for r in rows])
                    for w in (15, 20, 25, 30, 35):
                        add(f'w{w}', [r['seconds'] for r in rows if r['wave'] == w])
                    for block in (16, 21, 26, 31):
                        group = [r for r in rows if block <= r['wave'] < block + 5]
                        add(f'block{block}-time', [r['seconds'] for r in group])
                        add(f'block{block}-hurt', [r['hurt'] for r in group])
                        add(f'block{block}-clean', [int(r['clear'] and not r['help']) for r in group])
                    continue
                add('reached', [t[-1]['wave'] for t in trials])
                add('until-17-or-end', [t[15]['elapsed'] + 2.5 + scenario(t, 17)[3] if len(t) >= 17
                                        else scenario(t, 17, 0)[1] for t in trials])
                add('w10-entry', [t[8]['elapsed'] + 2.5 + scenario(t, 10)[3]
                                  for t in trials if len(t) >= 10])
                add('path-confirm', [scenario(t, 4, 0)[1] + 6.5 for t in trials
                                     if len(t) >= 5 and t[4]['ranks'] > 9])
                for w in (4, 5, 9, 10, 12, 15, 20, 25, 30, 35):
                    wins = [t for t in trials if len(t) >= w and t[w-1]['clear']]
                    add(f'w{w}-elapsed', [t[w-1]['elapsed'] for t in wins])
                    add(f'w{w}-tree', [scenario(t, w)[3] for t in wins])
                    add(f'w{w}-paced', [scenario(t, w, 0)[1] for t in wins])
                    for col in ('pre', 'post', 'heal', 'hurt', 'seconds'):
                        add(f'w{w}-{col}', [t[w-1][col] for t in wins])
                if style == 'normal' and path == 'all':
                    for w in range(1, 16):
                        group = [r for r in rows if r['wave'] == w and r['clear']]
                        assert len({(r['xp'], r['level']) for r in group}) == 1
                        xp.append([label, w, int(group[0]['xp']), int(group[0]['level']), len(group)] +
                                  [round(statistics.median(r[k] for r in group), 2)
                                   for k in ('seconds', 'elapsed', 'empty', 'firstHit', 'release', 'travel', 'still')])
                stops = (5, 10, 15, 35)
                for fixed, factor in [(6, 1)] + ([(3, 0), (30, 2)] if path == 'all' else []):
                    bundle = [[[scenario(runs[style, k, s], w, fixed, factor) for k in keys]
                               for w in stops] for s in seeds]
                    ci = bootstrap(bundle) if path == 'all' and fixed == 6 else [('', '')] * 7
                    last = None
                    for i, w in enumerate(stops):
                        attempts = [a for group in bundle for a in group[i]]
                        wins = [a for a in attempts if a[2]]
                        loss = [a for a in attempts if not a[2]]
                        rpm = rate(attempts)
                        farms.append(prefix + [fixed, factor, w, len(attempts), len(wins),
                                     int(sum(x[0] for x in attempts)), round(sum(x[1] for x in attempts)/60, 2),
                                     round(rpm, 2), *ci[i], round(100 * (rpm/last-1), 2) if last else '',
                                     *(ci[3+i] if last else ('', '')), round(rate(wins), 2) if wins else '',
                                     round(rate(loss), 2) if loss else '', round(2*rpm, 2)])
                        last = rpm
    save('distributions.csv', ['version', 'policy', 'path', 'metric', *columns], stats)
    save('earnings.csv', ['version', 'policy', 'path', 'overhead', 'treeFactor', 'stop', 'starts',
         'wins', 'base', 'minutes', 'rate', 'low', 'high', 'gainPct', 'gainLow', 'gainHigh',
         'winsRate', 'failedRate', 'doubleNoLatency'], farms)
    save('xp.csv', ['version', 'wave', 'xp', 'level', 'clears', 'combat', 'elapsed', 'empty', 'firstHit',
         'lastSpawn', 'distance', 'stationaryInput'], xp)


if __name__ == '__main__':
    report(sys.argv[1:] or ['before', 'after'])
    if len(sys.argv) == 1:
        paired(read('before'), read('after'))
