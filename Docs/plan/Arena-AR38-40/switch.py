"""Paired, unassisted normal purchases through W12. Includes every failed start."""
import random

from report import rate, read, save, scenario, summary


def compare():
    reference = read('after')
    runs = read('switch')
    rows = []
    paths = sorted({k[1] for k in runs})
    styles = ('normal', 'switch-inner', 'switch-orbit', 'switch-outer', 'switch-kite')
    assert len(paths) == 7 and len(runs) == 12 * len(paths) * len(styles)
    for path in paths:
        for style in styles:
            starts = [runs[style, path, seed] for seed in range(12)]
            for seed, t in enumerate(starts):
                normal = reference['normal', path, seed]
                assert runs['normal', path, seed] == normal
                assert [dict(r, style='normal') for r in t[:12]] == normal[:12]
                for r in t[12:]:
                    matched = reference['lab-normal', path, seed][int(r['wave']) - 13]
                    assert r['hash'] == matched['hash'] and r['ranks'] == 29 and not r['help']
            final = [t[-1] for t in starts]
            changed = [t for t in starts if len(t) >= 13]
            totals = [scenario(t, 35) for t in starts]
            rng = random.Random(3840)
            pairs = list(zip(totals, [scenario(runs['normal', path, s], 35) for s in range(12)]))
            gain = []
            for _ in range(4000):
                current, baseline = zip(*rng.choices(pairs, k=12))
                gain.append(100 * (rate(current) / rate(baseline) - 1))
            gain.sort()
            rows.append([path, style, len(starts), len(changed),
                         *summary(r['wave'] for r in final)[1:],
                         sum(len(t) > len(reference['normal', path, i]) for i, t in enumerate(starts)),
                         sum(len(t) < len(reference['normal', path, i]) for i, t in enumerate(starts)),
                         sum(int(r['clear']) for r in final), sum(r['seconds'] >= 160 for r in final),
                         int(sum(r['attacks'] for t in changed for r in t[12:])),
                         int(sum(a[0] for a in totals)), round(sum(a[1] for a in totals) / 60, 2),
                         round(rate(totals), 2), round(gain[99], 2), round(gain[3899], 2)])
    save('switch.csv', ['path', 'policy', 'starts', 'entered13', 'min', 'p50', 'p90', 'max',
                        'deeper', 'shallower', 'cleared35', 'timeout', 'attacksFrom13', 'base',
                        'modeledMinutes', 'basePerMinute', 'gainLowPct', 'gainHighPct'], rows)


if __name__ == '__main__':
    compare()
