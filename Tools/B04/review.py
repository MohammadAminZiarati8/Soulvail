"""Package the two 24 fps Run takes and a half-speed detail comparison from B04 captures."""
from pathlib import Path
import csv
import subprocess
import sys
from PIL import Image, ImageDraw, ImageFont

root = Path("Builds/B04")
frames = root / "Final"
art = Path("art/Dervish/Review")
names = ["Fan1", "Fan2", "Fan3", "Fan4", "Dance1", "Dance2", "Dance3"]
actions = ["Stationary", "Moving", "Wind Glide"]
grounds = ["mode.jungle", "mode.sunscar"]
title = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 24)
small = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 20)
bg = "#111922"
aqua = "#73e7fa"
with (frames / "frames.csv").open() as f:
    times = {row[0]: float(row[3]) for row in csv.reader(f)}


def label(name):
    return ("Fan of Blades" if name.startswith("Fan") else "Dancing Blades") + "   /   Rank " + name[-1]


def read(prefix, name, motion, frame):
    key = f"{prefix}-{name}-{motion}-{frame:02d}"
    if frame > (3 if prefix == "Side" else 0):
        prev = f"{prefix}-{name}-{motion}-{frame-1:02d}"
        assert abs(times[key] - times[prev] - 1 / 24) < 0.0001, key
    with Image.open(frames / (key + "-720.jpg")) as image:
        assert image.size == (1280, 720)
        return image.copy()


def sheet(prefix, key, samples, size, scale):
    w, h = size
    sheet = Image.new("RGB", (w * len(samples) * 3, (h + 30) * 7), bg)
    draw = ImageDraw.Draw(sheet)
    for row, name in enumerate(names):
        for motion, action in enumerate(actions):
            left, top = motion * w * len(samples), row * (h + 30)
            draw.text((left + 10, top), label(name) + "     " + action, fill=aqua, font=small)
            for i, index in enumerate(samples):
                im = read(prefix, name, motion, index)
                x, y = 640, 320 if prefix != "Side" else 360
                a, b = int(w * scale / 2), int(h * scale / 2)
                tile = im.crop((x-a, y-b, x+a, y+b)).resize(size)
                sheet.paste(tile, (left + i*w, top + 30))
    sheet.save(root / (key + ".jpg"), quality=95)


def movie(prefix, key):
    ffmpeg = next(Path("Builds/B03/MediaTools/imageio_ffmpeg/binaries").glob("ffmpeg*.exe"))
    close = prefix == "Detail"
    path = art / ("B04-" + key + ".mp4")
    with subprocess.Popen([str(ffmpeg), "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24",
                           "-s", "1280x784", "-framerate", "12" if close else "24", "-i", "pipe:0",
                           "-c:v", "libx264", "-threads", "4", "-crf", "16", "-pix_fmt", "yuv420p",
                           "-movflags", "+faststart", str(path)], stdin=subprocess.PIPE) as proc:
        for name in names:
            for motion, action in enumerate(actions):
                for frame in range(3, 17) if close else range(36):
                    view = Image.new("RGB", (1280, 784), bg)
                    draw = ImageDraw.Draw(view)
                    draw.text((26, 13), label(name), fill="white", font=title)
                    draw.text((622, 13), action, fill=aqua, font=title, anchor="mt")
                    draw.text((1250, 15), "Run detail  /  Side     0.5×" if close else key + "     1×",
                              fill="white", font=small, anchor="rt")
                    draw.rectangle((0, 60, 1280 * ((frame-2)/14 if close else (frame+1)/36), 63), fill=aqua)
                    image = read(prefix, name, motion, frame)
                    if close:
                        side = read("Side", name, motion, frame)
                        view.paste(image.crop((320, 0, 960, 720)), (0, 64))
                        view.paste(side.crop((320, 0, 960, 720)), (640, 64))
                    else:
                        view.paste(image, (0, 64))
                    proc.stdin.write(view.tobytes())
        proc.stdin.close()
        assert proc.wait() == 0
    subprocess.run([str(ffmpeg), "-v", "error", "-xerror", "-i", str(path), "-f", "null", "-"], check=True)


def gallery(fan):
    group = names[:4] if fan else names[4:]
    w, h = 448, 320
    view = Image.new("RGB", (w * 3 + 32, (h + 54) * len(group) + 60), bg)
    draw = ImageDraw.Draw(view)
    for motion, action in enumerate(actions):
        draw.text((12 + w // 2 + motion * (w + 4), 12), action, fill=aqua, font=title, anchor="mt")
    for row, name in enumerate(group):
        y = 52 + row * (h + 54)
        for motion in range(3):
            prefix = grounds[(row + motion) % 2]
            index = (22 if row == 3 else 18) if fan else (30 if motion == 0 else 25)
            im = read(prefix, name, motion, index)
            x = 12 + motion * (w + 4)
            left = 416 - (96 if fan and motion == 2 else 0)
            top = 128 if fan else 188
            view.paste(im.crop((left, top, left + w, top + h)), (x, y))
        detail = (["5 blades", "7 blades", "3 hits per blade", "2 volleys  /  6° offset"] if fan else
                  ["3 blades  /  3 s", "5 blades  /  3 s", "5 blades  /  4.5 s  /  extended radius"])[row]
        draw.text((12, y + h + 6), label(name), fill="white", font=title)
        draw.text((3 * w + 16, y + h + 10), detail, fill=aqua, font=small, anchor="rt")
    view.save(art / ("B04-Fan.jpg" if fan else "B04-Dance.jpg"), quality=96, subsampling=0)


if "warning" in sys.argv:
    import numpy as np
    # Screen-space proxy only. Crop to the telegraph, excluding health bars and HUD.
    with (root / "warnings.csv").open("w", newline="") as out:
        writer = csv.writer(out)
        writer.writerow(["mode", "rank", "motion", "frame", "orange"])
        for prefix in grounds:
            areas = []
            for name in names:
                for motion in range(3):
                    for frame in range(36):
                        crop = read(prefix, name, motion, frame).crop((602, 255, 732, 364))
                        r, g, b = np.array(crop, dtype=int).transpose(2, 0, 1)
                        count = int(((r > 164) & (r - g > 65) & (r - b > 90) & (g > b)).sum())
                        writer.writerow([prefix, name, motion, frame, count])
                        areas.append((count, name, motion, frame))
            print(prefix, len(areas), min(areas), max(areas))

if "gallery" in sys.argv:
    gallery(True)
    gallery(False)
if "sheet" in sys.argv:
    for prefix, key in zip(grounds, ["Jungle", "Sunscar"]):
        sheet(prefix, key, [8, 14, 21, 28], (152, 120), 2)
    for prefix in ("Detail", "Side"):
        sheet(prefix, prefix, [6, 9, 11, 14], (140, 116), 3)
if "movie" in sys.argv:
    for prefix, key in zip(grounds + ["Detail"], ["Jungle", "Sunscar", "Detail"]):
        movie(prefix, key)
