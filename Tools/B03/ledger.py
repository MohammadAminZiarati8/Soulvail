"""Validate fresh NUnit output, retain the exact nonpass list and compare the two revisions."""
from collections import Counter
import csv
from datetime import datetime, timezone
import json
from pathlib import Path
import xml.etree.ElementTree as ET

root = Path("Builds/B03")
candidate = root / "Candidate"
rows, exceptions, runs = [], [], {}
for f in [*root.glob("*.xml"), *candidate.glob("*.xml")]:
    submission = json.loads(f.with_suffix(".json").read_text())
    suite = ET.parse(f).getroot()
    start = datetime.fromisoformat(suite.get("start-time")).replace(tzinfo=timezone.utc)
    assert start > datetime.fromisoformat(submission["start"]), f
    cases = list(suite.iter("test-case"))
    counts = [int(suite.get(key)) for key in ("total", "passed", "failed", "inconclusive", "skipped")]
    assert len(cases) == counts[0] == sum(counts[1:]), f
    rows.append([f.stem, submission["start"], suite.get("start-time"), suite.get("end-time"), *counts])
    runs[f.stem] = Counter((c.get("fullname"), c.get("result"), c.get("label", "")) for c in cases)
    for c in cases:
        if c.get("result") != "Passed":
            message = c.findtext("failure/message") or c.findtext("reason/message") or ""
            exceptions.append([f.stem, c.get("fullname"), c.get("result"), c.get("label", ""), message.strip()])


def write(name, columns, data):
    with (root / name).open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file)
        writer.writerow(columns.split())
        writer.writerows(data)


write("runs.csv", "run submitted start end total passed failed inconclusive skipped", sorted(rows, key=lambda x: x[1]))
write("nonpass.csv", "run fullname result label message", exceptions)
for control, final in [("Control", "Edit"), ("ControlPlay", "Play"), ("Ordered", "Play"), ("ControlPlay", "Isolated")]:
    if control not in runs or final not in runs:
        continue
    a, b = runs[control], runs[final]
    if final == "Play":
        names = {name for name, result, label in a}
        b = Counter({k: n for k, n in b.items() if k[0] in names})
    elif final == "Isolated":
        names = {name for name, result, label in b}
        a = Counter({k: n for k, n in a.items() if k[0] in names})
    delta = [(run, *item) for run, changes in [(control, a-b), (final, b-a)] for item in changes.elements()]
    report = "Ordered" if control == "Ordered" else final
    write(report + "Delta.csv", "run fullname result label", delta)
    print(report, sum((a & b).values()), "matching outcomes,", len(delta), "differences")
for row in rows:
    print(row[0], row[2], *row[4:])
