"""Paired death replays and carry-over controls. Read audit.csv.gz beside this file."""
import collections
import csv
import gzip

from report import read, root, save, summary


def audit():
    reference = read('after')
    trials = collections.defaultdict(list)
    with gzip.open(root / 'audit.csv.gz', 'rt') as stream:
        for r in csv.DictReader(stream):
            trials[r['style'], r['path'], int(r['seed'])].append(r)

    replay = []
    with (root / 'deaths.csv').open() as source:
        for death in csv.DictReader(source):
            path, seed, wave = death['path'], int(death['seed']), int(death['wave'])
            rows = [trials['step' + str(i), path, seed][0] for i in range(25)]
            end = float(death['seconds'])
            control = rows[8]
            assert control['clear'] == '0' and float(control['seconds']) == end
            assert float(control['hurt']) == float(death['damage'])
            assert all(int(r['wave']) == wave and r['hash'] == control['hash'] for r in rows)
            walks = rows[:8]
            clears = sum(int(r['clear']) for r in walks)

            def survives(arm):
                return sum(r['clear'] == '1' or float(r['seconds']) >= end + 1 for r in arm)

            extra = survives(walks)
            prior = reference['normal', path, seed][-2]
            replay.append([path, seed, wave, death['card'], prior['post'], end, extra, clears,
                           survives(rows[9:17]), survives(rows[17:25]),
                           *['clear' if int(r['clear']) else r['seconds'] for r in walks]])
    save('walks.csv', ['path', 'seed', 'wave', 'card', 'previousHpPct', 'controlDeath', 'past1sOrClear',
                       'clears', 'movementRequest', 'earlierWalk', 'E', 'NE', 'N', 'NW', 'W', 'SW', 'S', 'SE'], replay)
    print('original deaths, survived +1s or cleared, cleared',
          len(replay), sum(r[6] > 0 for r in replay), sum(r[7] > 0 for r in replay))

    # Measure survival and speed separately. Give timeouts the full 160 s
    # observation window. HP resets here, so also check the carry runs below.
    blocks = []
    for path in sorted({k[1] for k in trials}):
        for start in range(16, 32, 5):
            for style in ('lab-normal', 'lab-orbit', 'lab-still', 'lab-front', 'lab-slow'):
                rows = [r for seed in range(12) for r in reference[style, path, seed]
                        if start <= r['wave'] < start + 5]
                assert len(rows) == 60
                blocks.append([path, start, style, len(rows),
                               sum(bool(r['clear'] and not r['help']) for r in rows),
                               sum(not r['clear'] for r in rows),
                               *summary(r['seconds'] for r in rows)[2:4],
                               *summary(r['hurt'] for r in rows)[2:4]])
    save('blocks.csv', ['path', 'from', 'style', 'waves', 'clean', 'timeouts', 'secondsP50',
                        'secondsP90', 'damageP50', 'damageP90'], blocks)

    table = []
    for path in sorted({k[1] for k in trials}):
        for style in ('carry-walk', 'carry-still', 'carry-orbit'):
            sample = [trials[style, path, seed] for seed in range(12)]
            assert all(t and all(int(r['wave']) == 13 + i and int(r['ranks']) == 29 and not int(r['help'])
                                 for i, r in enumerate(t)) for t in sample)
            last = [t[-1] for t in sample]
            for t in sample:
                for r in t:
                    assert r['hash'] == reference['lab-normal', path, int(r['seed'])][int(r['wave']) - 13]['hash']
            minutes = sum(float(r['seconds']) + (0 if i == 0 else 6 if int(r['wave']) % 5 == 1 else 2.5)
                          for t in sample for i, r in enumerate(t)) / 60
            table.append([path, style, *summary([int(r['wave']) for r in last]), sum(int(r['clear']) for r in last),
                          sum(float(r['seconds']) >= 160 for r in last), round(minutes, 2),
                          round(sum(int(r['base']) - 126 for r in last)/minutes, 2)])
    fresh = []
    for path in sorted({k[1] for k in trials}):
        for style in ('still', 'orbit'):
            sample = [trials[style, path, seed] for seed in range(12)]
            assert all(t and all(int(r['wave']) == i + 1 and not int(r['help']) for i, r in enumerate(t))
                       for t in sample)
            last = [t[-1] for t in sample]
            fresh.append([path, style, *summary([int(r['wave']) for r in last]),
                          sum(int(r['level']) == 30 for r in last),
                          sum(float(r['seconds']) >= 160 for r in last)])
    save('fresh.csv', ['path', 'policy', 'starts', 'min', 'p50', 'p90', 'max', 'cap', 'timeout'], fresh)
    save('carry.csv', ['path', 'policy', 'starts', 'min', 'p50', 'p90', 'max', 'cleared36', 'timeout',
                       'segmentMinutes', 'incrementalBasePerMinute'], table)


if __name__ == '__main__':
    audit()
