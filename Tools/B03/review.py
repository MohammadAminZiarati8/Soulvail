"""Assemble the Unity review from camera captures without altering the game image."""
from pathlib import Path
import csv
import shutil
import subprocess
import sys
from PIL import Image

root = Path("Builds/B03")
out = root / "Candidate/FinalFrames"
art = Path("art/Dervish/Review")
ffmpeg = next((root / "MediaTools/imageio_ffmpeg/binaries").glob("ffmpeg*.exe"), None)
streams = {"Jungle": ("mode.jungle-B03", 0, 320), "Sunscar": ("mode.sunscar-B03", 0, 320),
           "Detail": ("Detail", 80, 176)}


def sheet(name, prefix, start, count):
    # Native-resolution samples for the camera centre. Keep all original frames.
    for block in range(start, start + count, 40):
        page = Image.new("RGB", (1600, 1000))
        for i in range(40):
            if block + i >= start + count:
                break
            with Image.open(out / f"{prefix}-{block+i:03d}-720.jpg") as im:
                assert im.size == (1280, 720)
                if name == "Detail":
                    tile = im.crop((320, 120, 960, 520)).resize((320, 200))
                else:
                    tile = im.crop((480, 240, 800, 440))
                page.paste(tile, (i % 5 * 320, i // 5 * 200))
        page.save(root / f"{name}-{block:03d}.jpg", quality=94)


def movie(name, prefix, start, count):
    assert ffmpeg and len(list(out.glob(prefix + "-*-720.jpg"))) == count
    with (out / "frames.csv").open(newline="") as log:
        times = [float(row[3]) for row in csv.reader(log) if row[0].startswith(prefix + "-")]
    assert len(times) == count and all(abs(y-x-0.05) < 0.0001 for x, y in zip(times, times[1:]))
    dest = root / ("B03-" + name + ".mp4")
    subprocess.run([str(ffmpeg), "-v", "error", "-y", "-framerate", "20", "-start_number", str(start),
                    "-i", str(out / (prefix + "-%03d-720.jpg")), "-frames:v", str(count),
                    "-c:v", "libx264", "-threads", "4", "-crf", "16", "-pix_fmt", "yuv420p",
                    "-movflags", "+faststart", str(dest)], check=True)
    subprocess.run([str(ffmpeg), "-v", "error", "-xerror", "-i", str(dest), "-f", "null", "-"], check=True)
    shutil.copyfile(dest, art / dest.name)


def stills():
    for name, prefix, frame in (("Razor", "mode.jungle-B03", 168),
                                ("Glide", "mode.sunscar-B03", 223),
                                ("Grips", "Detail", 201)):
        with Image.open(out / f"{prefix}-{frame:03d}-720.jpg") as im:
            im.save(art / ("B03-" + name + ".png"))


if __name__ == "__main__":
    for job in sys.argv[1:]:
        if job == "stills":
            stills()
            continue
        assert job in ("movie", "sheet")
        for key, args in streams.items():
            (movie if job == "movie" else sheet)(key, *args)
