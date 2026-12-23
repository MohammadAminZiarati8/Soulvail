"""Run from the root with python -B Tools/B03/check.py [--candidate] LABEL EditMode|PlayMode [filters]."""
import json
from pathlib import Path
import sys

sys.path.insert(0, str(Path("Tools/B02").resolve()))
import lane

candidate = "--candidate" in sys.argv
if candidate:
    sys.argv.remove("--candidate")
lane.out = lane.root / "Builds/B03"
if candidate:
    lane.out /= "Candidate"
lane.lane = lane.out / "Project"
lane.assets = lane.lane / "Assets/_Project"


def init():
    lane.out.mkdir(parents=True, exist_ok=True)
    lane.init()
    # Resolve the identical large registry payload from the local pinned cache.
    manifest = lane.lane / "Packages/manifest.json"
    data = json.loads(manifest.read_text())
    name = "com.unity.ai.assistant"
    package = next((lane.root / "Library/PackageCache").glob(name + "@8d1e3e89e3a7"))
    assert json.loads((package / "package.json").read_text())["version"] == data["dependencies"][name]
    data["dependencies"][name] = "file:" + package.as_posix()
    manifest.write_text(json.dumps(data, indent=2))


if __name__ == "__main__":
    command, *args = sys.argv[1:]
    if command == "init":
        init()
    elif command == "sync":
        assert candidate
        lane.sync()
    elif command == "capture":
        label, = args
        frames = lane.out / (label + "Frames")
        frames.mkdir()
        lane.run(label, "PlayMode", "BladedancerAtSpeed", envextra={"SOULVAIL_CAPTURE": str(frames)})
    else:
        lane.run(command, *args)
