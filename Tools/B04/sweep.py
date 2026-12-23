"""From the repository root after the B04 Jungle BakeMesh run and B02 label export."""
import ast
import csv
import json
from pathlib import Path
import subprocess
import sys
import numpy as np

sys.path.insert(0, "Tools/B02")
from refit import refit

# B05 uses the same labelled skin, grips and measurement kernel.
folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("Builds/B04/Geometry")
d = json.loads(Path("Builds/B02/AuditB04/Dervish_Body.json").read_text())
with (folder / "B.body").open("rb") as f:
    n, m = np.fromfile(f, "i", 2)
    tri = np.fromfile(f, "i", m).reshape(-1, 3)
    coords = np.fromfile(f, "f", n * 3).reshape(n, 3)
v = np.array(d["vertices"]) * [-1, 1, 1]
mapping = {tuple(p): key for p, key in zip(v, d["parts"])}
names = []
for p in coords:
    key = mapping.get(tuple(p))
    if key is None:
        err = np.sum((v - p)**2, axis=1)
        assert err.min() < 1e-11
        key = d["parts"][err.argmin()]
    names.append(key)
for face in tri:
    labels = [names[i] for i in face]
    if len(set(labels)) > 1:
        assert all("Curl" in label for label in labels)
        for i in face:
            names[i] = max(labels, key=labels.count)
assert all(names[i] == names[j] == names[k] for i, j, k in tri)
(folder / "surfaces.txt").write_text("\n".join(names) + "\n")

# Reuse B02's equipment pairs and BVH refit with the checked-in DA04 triangle kernel.
assignments = ast.parse(Path("Tools/B02/geometry.py").read_text(encoding="utf-8")).body
blocks = {a.targets[0].id: ast.literal_eval(a.value) for a in assignments if isinstance(a, ast.Assign)}
s = Path("Tools/DA04/Clearance.cs").read_text()
s = s.replace("Builds/DA04", folder.as_posix()).replace("fan.n + 4", "fan.n").replace("2 * stride + 40", "2 * stride")
s = s.replace("Part(group, i);", 'Part(group, i); if (label.StartsWith("Vane")) Part("Vane", i);')
for path in ("Tools/DA05/measure_motion.py", "Tools/DA06/geometry.py"):
    text = Path(path).read_text()
    start = text.index("foreach (var side in new[]")
    s = s.replace("var lines =", text[start:text.index("var lines =", start)] + "var lines =")
s = s.replace("var lines =", blocks["extra"] + "var lines =")
s = s.replace("reports[k] =", blocks["floor"] + "        reports[k] =")
s = s.replace("outside,ankleL,ankleR", "glide,angle,charges")
s = s.replace("p.Item2)) }.Concat", 'p.Item2)) + ",soleL,soleR,fanL,fanR,head,wrap,hair,armL,armR,vane" }.Concat')
(folder / "Sweep.cs").write_text(refit(s))
subprocess.run(["dotnet", "run", "--file", folder / "Sweep.cs", "-c", "Release"], check=True)

with (folder / "clearance.csv").open() as f:
    reader = csv.reader(f)
    header = next(reader)
    data = list(reader)
steps = int(sys.argv[2]) if len(sys.argv) > 2 else 96
takes = int(sys.argv[3]) if len(sys.argv) > 3 else 21
assert len(data) == takes * steps
assert all(data[i][0] == data[i // steps * steps][0] for i in range(len(data)))
mm = np.array([row[6:] for row in data], dtype=float) * 870
assert np.isfinite(mm).all()
keys = header[6:]
with (folder / "minima.csv").open("w", newline="") as out:
    table = csv.writer(out)
    table.writerow(["study", "surfaces", "frame", "time", "mm"])
    for first in range(0, len(data), steps):
        for i, key in enumerate(keys):
            j = first + mm[first:first + steps, i].argmin()
            table.writerow([data[j][0], key, *data[j][1:3], mm[j, i]])
for i, key in enumerate(keys):
    j = mm[:, i].argmin()
    if mm[j, i] <= 0 or key in ("fanL", "fanR", "soleL", "soleR", "Fan.l/Fan.r", "Boot.l/Boot.r"):
        print(key, (mm[:, i] <= 0).sum(), data[j][:3], mm[j, i])
print("frames", len(data), "pairs", len(keys) - 10)
