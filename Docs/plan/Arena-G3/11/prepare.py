"""Install only the selected measurement driver in an unlocked disposable project."""
from pathlib import Path
import sys

here = Path(__file__).resolve().parent
src = here.parents[1] / "Arena-AR38-40"
root = Path(sys.argv[1]).resolve()
assert not (root / "Temp/UnityLockfile").exists()
tests = root / "Assets/_Project/Tests/Game/Arena"
old = not (root / "Assets/_Project/Core/Content/ArenaBalance.cs").exists()
files = ["ArenaPilot.cs", "ArenaFlowTests.Balance.cs", "GrowthComparison.cs"]
driver = (src / files[1]).read_text()

def edit(a, b):
    global driver
    assert driver.count(a) == 1, a
    driver = driver.replace(a, b)

edit('[Test, Timeout(900000)]\n    ', '')
edit('int count = int.Parse(Environment.GetEnvironmentVariable("SEEDS"));',
     '''int[] seeds = { 1, 7 };
        string[] builds = { "ranger.marksman", "bladedancer", "axe-master" };
        Assert.That(styles.All(s => s is "normal" or "lab-normal" or "lab-entry" or "lab-cap" ||
            s.StartsWith("step") && int.Parse(s.Substring(4)) is >= 0 and <= 24));''')
edit('Enumerable.Range(0, count)', 'seeds')
edit('from key in Paths', 'from key in builds')
edit('where !style.StartsWith("step") || deaths.ContainsKey((seed, key))',
     '''where style != "lab-cap" || seed == 1
                   where !style.StartsWith("step") || deaths.ContainsKey((seed, key))
                   where !style.StartsWith("lab-") || deaths.Count == 0 || deaths.ContainsKey((seed, key))''')
edit('results.Add(play.Measure(job.seed, job.key, job.style, death));',
     '''string Run(ArenaFlowTests p) => p.Measure(job.seed, job.key, job.style, death);
                string rows = Run(play);
                if (!job.style.StartsWith("step"))
                {
                    var control = new ArenaFlowTests { _catalog = _catalog, _observe = false };
                    Array.Copy(_pads, control._pads, _pads.Length);
                    try
                    {
                        Assert.AreEqual(rows, Run(control), job.ToString());
                        Assert.AreEqual(play._digest, control._digest, job.ToString());
                    }
                    finally { control.Stop(); }
                }
                else if (job.style != "step8")
                {
                    results.Add(rows);
                    return;
                }
                File.WriteAllText(Path.Combine(dir, $"{job.style}-{job.key}-{job.seed}.tsv"),
                    play._trace.ToString() + $"0\\t0\\tdigest\\t{play._digest}\\n");
                results.Add(rows);''')
edit('var output = new System.Text.StringBuilder();',
     '''bool cap = style == "lab-cap";
        int prepEnd = style == "lab-entry" ? 10 : 12;
        int stop = cap ? 51 : lab ? prepEnd + 1 : step >= 0 ? death.Wave : 14;
        if (lab && death.Wave == stop)
            step = int.Parse(Environment.GetEnvironmentVariable("TURN"));
        if (_observe)
            Listen(lab ? stop : step >= 0 ? death.Wave : 1);
        var output = new System.Text.StringBuilder();''')
edit('w <= (lab || carry ? 36 : step >= 0 ? death.Wave : 35)', 'w <= stop')
edit('bool prep = (lab || carry) && w <= 12;', 'bool prep = lab && w <= prepEnd;')
edit('float start = State.ArenaCombatSeconds;', '''if (_observe && !prep)
                Describe(plan);
            float start = State.ArenaCombatSeconds;''')
edit('if (prep && age > 160)\n                    _world.PlayerPosition = new Vector3(0, 0, (int)age % 2 == 0 ? 6 : -6);', '''if (prep && age >= 160)
                    throw new Exception("setup timeout");
                if (cap && w == 12 && resting)
                {
                    // The natural shop and remaining W12 rest still run.
                    SkipDraws();
                    w = 50;
                }''')
edit('if (!prep && fight)\n                        help++;',
     '''if (!prep && fight)
                    {
                        help++;
                        Note("refill", State.PlayerHp, State.PlayerMaxHp);
                    }''')
edit('Integrate(pets);', '''if (fight && _observe && !prep)
                    BeforeFrame();
                Integrate(pets);''')
edit('age = State.ArenaCombatSeconds - start;', '''DigestFrame();
                if (fight && _observe && !prep)
                    AfterFrame();
                age = State.ArenaCombatSeconds - start;''')
edit('if (!clear)\n                {\n                    if (!lab || !_run.IsRunning)\n                        return output.ToString();\n                    prep = true;\n                    _world.PlayerPosition = default;\n                    continue;\n                }',
     '''if (_observe && !prep)
                    FinishSample(clear, w);
                if (!clear)
                    return output.ToString();''')
edit('_run.SettleFullTree();', '''_run.SettleFullTree();
                    Note("shop", State.TakenNodeCount, State.SkillPoints, string.Join("|", State.TakenNodeIds));
                }
                if (w == stop)
                {
                    return output.ToString();''')
probe = (here / files[2]).read_text()
if old:
    probe = '#define HISTORICAL\n' + probe.replace('_run.ArenaElapsedSeconds',
        'Read<object>("Arena").GetType().GetProperty("ElapsedSeconds", Internal).GetValue(Read<object>("Arena"))')
for name, data in zip(files, [(src / files[0]).read_text(), driver, probe]):
    target = tests / name
    if target.exists():
        assert target.read_text() == data, f"Remove previous probe first: {target}"
    else:
        target.write_text(data, newline="\n")
print("Historical" if old else "Current", tests)
