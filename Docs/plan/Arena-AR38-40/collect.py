"""Collect PlayMode logs. Arguments are parent log directory then optional list of session names."""
import csv
import pathlib
import sys

from report import save

runs = {
    'ClockBase': ('before', 'real', 15),
    'Clock5': ('after', 'real', 5),
    'Clock10': ('after', 'real', 10),
    'ClockFinal': ('after', 'real', 15),
    'Learn': ('after', 'real-novice', 15),
    'U2': ('before', 'fixed50', 5),
    'UFinal': ('after', 'fixed50', 5),
    'Chase': ('after', 'fixed100', 35),
    'Edge': ('after', 'fixed100-edge', 35),
    'CarryPhysics': ('after', 'fixed100-assisted-orbit', 30),
    **{f'Earned/{seed}-{arm}': ('after', f'fixed100-earned-{arm}', 35)
       for seed in (1, 7) for arm in ('normal', 'orbit', 'kite')},
}


def collect(logs, selected):
    timeline, paid = [], []
    for name in selected:
        folder = logs / name
        version, mode, stop = runs[name]
        with (folder / 'settled.csv').open() as receipts:
            for receipt in csv.reader(receipts):
                path, seed, reached, cleared, base, wallet, elapsed, retry, wall = receipt
                assert int(wallet) == 500 + int(base)
                with (folder / (path + '.csv')).open() as events:
                    reader = csv.reader(events)
                    header = next(reader)
                    rows = list(reader)
                assert rows[-1][4] == 'paid' and rows[-1][-2] == base
                assert abs(float(elapsed) + float(retry) - float(wall)) < .002
                prefix = [name, version, mode, stop]
                timeline.extend(prefix + row for row in rows)
                rate = int(base) * 60 / float(wall)
                paid.append(prefix + receipt + ([round(rate, 2), round(2*rate, 2)]
                                                 if mode.startswith('real') else ['', '']))
    info = ['session', 'version', 'mode', 'stop']
    save('unity.csv', info + header, timeline)
    save('receipts.csv', info + ['path', 'seed', 'reached', 'cleared', 'base', 'wallet', 'endSeconds',
                                'retrySeconds', 'wallSeconds', 'baseRate', 'doubleNoLatency'], paid)


if __name__ == '__main__':
    collect(pathlib.Path(sys.argv[1]), sys.argv[2:] or runs)
