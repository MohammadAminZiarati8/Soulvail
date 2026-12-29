"""Summarize successive trials using their original logs. Pass the parent log directory."""
import collections
import csv
import pathlib
import sys

from report import rate, save, scenario, summary


def collect(folder):
    samples = collections.defaultdict(list)
    with (folder / 'runs.csv').open() as stream:
        for row in csv.DictReader(stream):
            samples[row['style'], row['path'], int(row['seed'])].append({
                k: float(row[k]) for k in ('clear', 'seconds', 'base', 'elapsed', 'wave', 'ranks', 'help')
            })
    normal = [rows for key, rows in samples.items() if key[0] == 'normal']
    lab = [r for key, rows in samples.items() if key[0] == 'lab-normal' for r in rows]
    assert len(normal) == 84

    def wins(style, wave, path=None):
        attempts = [t for k, t in samples.items() if k[0] == style and (not path or k[1] == path)]
        if attempts:
            return sum(int(t[-1]['wave'] >= wave and (t[-1]['wave'] > wave or t[-1]['clear'])) for t in attempts)
        return ''

    rates = [rate([scenario(t, stop) for t in normal]) for stop in (5, 10, 15)]
    return [summary(t[3]['elapsed'] for t in normal)[2], wins('novice', 5), *[round(x, 2) for x in rates],
            round(100 * (rates[1]/rates[0]-1), 2), len(lab), sum(r['help'] > 0 for r in lab) if lab else '',
            sum(not r['clear'] for r in lab) if lab else '', wins('carry-orbit', 36, 'packleader'),
            wins('carry-orbit', 36, 'ranger.marksman')]


if __name__ == '__main__':
    source = pathlib.Path(sys.argv[1])
    variants = [
        ('Baseline', .35, 8, 'original'),
        ('Trial3', .35, 10, 'guard cap and mixed spacing'),
        ('Trial4', 2, 10, 'as above'),
        ('Trial5', 2.5, 10, 'as above'),
        ('Trial6', 2.5, 8, 'restored template'),
        ('Jackal', 2.5, 8, 'W16+ single Slinger outside Horde'),
        ('Cross', 2.5, 8, 'W21+ two Slingers in Horde'),
        ('Lead', 2.5, 8, 'W16+ equal-cost Slingers in Normal Ambush Elite'),
    ]
    table = []
    for name, interval, gap, change in variants:
        if (source / name / 'runs.csv').exists():
            table.append([name, interval, gap, change, *collect(source / name)])
    save('trials.csv', ['trial', 'w2to4Interval', 'w2to4GroupGap', 'mix', 'w4Elapsed', 'noviceWins5',
                       'rate5', 'rate10', 'rate15', 'gain5to10Pct', 'labWaves', 'help', 'timeouts',
                       'orbitPack36', 'orbitMarks36'], table)
