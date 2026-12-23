"""Build the B05 gameplay, slow comparisons and warning measurements from Unity."""
from pathlib import Path
import csv
import subprocess
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

root = Path("Builds/B05")
frames = root / "Final"
art = Path("art/Dervish/Review")
ffmpeg = next(Path("Builds/B03/MediaTools/imageio_ffmpeg/binaries").glob("ffmpeg*.exe"))
title = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 24)
small = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 20)
bg, aqua = "#111922", "#73e7fa"
with (frames / "frames.csv").open() as f:
    times = {row[0]: float(row[3]) for row in csv.reader(f)}
takes = [(mixed, rank, motion) for mixed in (False, True) for rank in (1, 2, 3)
         for motion in range(3 if mixed else 1)]
grounds = ["mode.jungle", "mode.sunscar"]


def read(prefix, take, frame):
    mixed, rank, motion = take
    key = f"{prefix}-{'Mix' if mixed else 'Solo'}{rank}-{motion}-{frame:02d}"
    prev = key[:-2]+f"{frame-1:02d}"
    if prev in times:
        assert abs(times[key] - times[prev] - 1/24) < .00015, key
    with Image.open(frames/(key+"-720.jpg")) as image:
        assert image.size == (1280, 720)
        return image.copy()


def caption(take):
    mixed, rank, motion = take
    return "Thousand Cuts   /   Rank " + str(rank), (
        "All skills   /   " + ["Stationary", "Moving", "Wind Glide"][motion] if mixed else "Single target")


def movie(prefix, name):
    close = prefix == "Detail"
    compare = prefix == "Overlap"
    path = art / ("B05-"+name+".mp4")
    with subprocess.Popen([str(ffmpeg), "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24",
                           "-s", "1280x784", "-framerate", "12" if close else "24", "-i", "pipe:0",
                           "-c:v", "libx264", "-threads", "4", "-crf", "16", "-pix_fmt", "yuv420p",
                           "-movflags", "+faststart", str(path)], stdin=subprocess.PIPE) as proc:
        if compare:
            for take in takes[3:]:
                # Two real-time loops beside one half-speed pass of the same take.
                ground = grounds[(take[1]+take[2]) % 2]
                shots = [read(ground, take, i).crop((400, 60, 880, 600)).resize((640, 720))
                         for i in range(72)]
                for i in range(144):
                    view = Image.new("RGB", (1280, 784), bg)
                    draw = ImageDraw.Draw(view)
                    draw.text((22, 14), "1×   /   "+("Replay" if i >= 72 else "Run"), fill="white", font=title)
                    draw.text((640, 14), "   •   ".join(caption(take)), fill=aqua, font=title, anchor="mt")
                    draw.text((1256, 14), "0.5×   /   Slow", fill="white", font=title, anchor="rt")
                    for x, frame in ((0, i % 72), (640, i//2)):
                        draw.rectangle((x, 60, x+640*(frame+1)/72, 63), fill=aqua)
                        view.paste(shots[frame], (x, 64))
                    draw.line((640, 60, 640, 784), fill=bg, width=3)
                    proc.stdin.write(view.tobytes())
        for take in ([] if compare else takes):
            first = 18 if take[0] else 3
            seq = range(first, first+36) if close else range(72 if take[0] else 48)
            for i, index in enumerate(seq):
                view = Image.new("RGB", (1280, 784), bg)
                draw = ImageDraw.Draw(view)
                left, middle = caption(take)
                draw.text((26, 13), left, fill="white", font=title)
                draw.text((622, 13), middle, fill=aqua, font=title, anchor="mt")
                draw.text((1250, 15), "Run detail  /  Side     0.5×" if close else name + "     1×",
                          fill="white", font=small, anchor="rt")
                draw.rectangle((0, 60, 1280*(i+1)/len(seq), 63), fill=aqua)
                im = read(prefix, take, index)
                if close:
                    side = read("Side", take, index)
                    view.paste(im.crop((320, 0, 960, 720)), (0, 64))
                    view.paste(side.crop((320, 0, 960, 720)), (640, 64))
                else:
                    view.paste(im, (0, 64))
                proc.stdin.write(view.tobytes())
        proc.stdin.close()
        assert proc.wait() == 0
    subprocess.run([str(ffmpeg), "-v", "error", "-xerror", "-i", str(path), "-f", "null", "-"], check=True)


def sheet(prefix):
    w, h = 232, 150
    sheet = Image.new("RGB", (w*6, (h+25)*12), bg)
    draw = ImageDraw.Draw(sheet)
    for row, take in enumerate(takes):
        top = row*(h+25)
        draw.text((8, top), "     ".join(caption(take)), fill=aqua, font=small)
        first = 18 if take[0] else 3
        for i, sample in enumerate([2, 5, 9, 13, 21, 33]):
            im = read(prefix, take, first+sample)
            y = 360 if prefix == "Side" else 312
            a = 2 if prefix in grounds else 3
            tile = im.crop((640-w*a//2, y-h*a//2, 640+w*a//2, y+h*a//2))
            sheet.paste(tile.resize((w, h)), (i*w, top+25))
    sheet.save(root/(prefix+".jpg"), quality=95)


if "warning" in sys.argv:
    with (root/"warnings.csv").open("w", newline="") as out:
        writer = csv.writer(out)
        writer.writerow(["mode", "mixed", "rank", "motion", "frame", "orange"])
        for prefix in grounds:
            areas = []
            for take in takes:
                for frame in range(72 if take[0] else 48):
                    crop = read(prefix, take, frame).crop((602, 255, 732, 364))
                    r, g, b = np.array(crop, dtype=int).transpose(2, 0, 1)
                    count = int(((r > 164) & (r-g > 65) & (r-b > 90) & (g > b)).sum())
                    writer.writerow([prefix, *take, frame, count])
                    areas.append((count, take, frame))
            print(prefix, len(areas), min(areas), max(areas), flush=True)
if "sheet" in sys.argv:
    for prefix in grounds + ["Detail", "Side"]:
        sheet(prefix)
if "movie" in sys.argv:
    for prefix, key in zip(grounds + ["Detail", "Overlap"], ["Jungle", "Sunscar", "Detail", "Overlap"]):
        movie(prefix, key)
