"""Reduce the two FullDrawAndResume outputs. Pass the original and new sweep.csv paths."""
import collections
import csv
import hashlib
import pathlib
import sys

from report import save

bands = (1, 6, 11, 16, 21, 26, 31, 51)
cards = 'Normal Horde Elite Ambush Hunt Survival Hazard Boss DoubleBoss'.split()


def scan(label, path):
    groups = {w: collections.Counter() for w in bands}
    digest = hashlib.sha256()
    previous = False
    seen = set()
    with pathlib.Path(path).open(encoding='utf-8-sig') as source:
        for i, r in enumerate(csv.DictReader(source)):
            seed, wave = int(r['seed']), int(r['wave'])
            if seed < 0 or seed > 999:
                continue
            assert (seed, wave) == (i // 100, i % 100 + 1)
            digest.update(('|'.join(v for k, v in r.items() if k not in ('ticks', 'restore')) + '\n').encode())
            card, recipe = r['card'], r['recipe']
            g = groups[max(b for b in bands if b <= wave)]
            g['count'] += 1
            g[card] += 1
            g['fallback'] += int(r['fallback'] == 'True')
            if wave == 1:
                previous = False
            if 'Boss' in card:
                if wave >= 20 and not previous:
                    g['eligible'] += 1
                previous = card == 'DoubleBoss'
                if previous:
                    g['sandFirst'] += int('duneclaw' in recipe.split('|')[0])
                continue
            seen.update(a.split(':')[-1].rstrip('*!') for a in recipe.split('|'))
            guards = recipe.count('mossguard')
            g['multiShield'] += int(guards > 1)
            g['shieldWithHealer'] += int(guards > 0 and ('priest' in recipe or 'shaman' in recipe))
            g['maxShield'] = max(g['maxShield'], guards)
            g['maxBodies'] = max(g['maxBodies'], int(r['total']))
            g['maxCap'] = max(g['maxCap'], int(r['cap']))
            for name in ('budget', 'cost'):
                g[name] += int(r[name])
    assert len(seen) == 17 and sum(g['count'] for g in groups.values()) == 100000
    print(label, digest.hexdigest())
    for w, g in groups.items():
        n = g['count'] - g['Boss'] - g['DoubleBoss']
        yield [label, w, *[g[k] for k in metrics], round(g['budget']/n, 2), round(g['cost']/n, 2)]


if __name__ == '__main__':
    metrics = ['count', *cards, 'eligible', 'sandFirst', 'fallback', 'multiShield',
               'shieldWithHealer', 'maxShield', 'maxBodies', 'maxCap']
    data = [row for label, src in zip(('before', 'after'), sys.argv[1:]) for row in scan(label, src)]
    assert len(data) == 2 * len(bands)
    save('sweep.csv', ['version', 'from', *metrics, 'regularBudget', 'regularCost'], data)
