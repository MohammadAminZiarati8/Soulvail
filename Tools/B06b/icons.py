"""Run from the repo root with resvg-py. Each drawing uses a 256-unit transparent artboard."""
from pathlib import Path
from resvg_py import svg_to_bytes

INK, WHITE, SILVER, CYAN, LIGHT, WINE, IVORY = (
    "#0a1323", "#fbfdff", "#b9c9dc", "#29d6ec", "#a3f9ff", "#94293f", "#fff1d9")


def path(d, fill=WHITE, stroke=8):
    return f'<path d="{d}" fill="{fill}" stroke="{INK}" stroke-width="{stroke}" stroke-linejoin="round"/>'


def turn(angle, drawing, y=128):
    return f'<g transform="rotate({angle} 128 {y})">{drawing}</g>'


def save(name, drawing):
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256">{drawing}</svg>'
    Path(f"Assets/_Project/Art/UI/Icons/Icon_{name}.png").write_bytes(svg_to_bytes(svg_string=svg))


spark = "M0 -34 L9 -9 28 0 9 9 0 34 -9 9 -28 0 -9 -9Z"

# A single polished fan blade, double bevel and the B02 diamond ferrule.
save("BladeMastery",
     turn(38, path("M128 -14 Q74 50 91 135 L128 187 165 135 Q182 50 128 -14Z")
          + path("M128 -6 L128 172 161 132 Q176 48 128 -6", SILVER, 0)
          + path("M128 13 L110 117 128 147 146 117Z", LIGHT, 0)
          + path("M128 13 L128 147 146 117Z", CYAN, 0)
          + path("M71 130 L128 165 185 130 170 174 128 205 86 174Z", IVORY)
          + path("M128 151 L164 192 128 239 92 192Z", WINE)
          + path("M128 171 L143 192 128 214 113 192Z", IVORY, 0))
     + '<g transform="translate(56 58)">' + path(spark) + '</g>')

# Five separate missiles spreading out from a single pivot.
save("FanOfBlades", ''.join(turn(a,
     path("M128 219 L109 115 128 83 147 115Z", CYAN, 7)
     + path("M128 40 L149 94 128 132 107 94Z")
     + path("M128 49 L144 94 128 125Z", SILVER, 0), 187) for a in [-49, 49, -24, 24, 0])
     + path("M57 179 Q128 126 199 179 L128 230Z", WINE)
     + path("M57 179 Q128 126 199 179 L183 191 Q128 155 73 191Z", IVORY, 6)
     + path("M128 169 L154 199 128 232 102 199Z", LIGHT))

# Twin mirrored waves flanking the bonus central razor.
wing = (path("M12 52 Q86 76 112 191 Q23 166 12 52Z", CYAN)
        + path("M18 60 Q78 83 105 182 Q47 141 18 60", WHITE, 0))
save("RazorDance", wing + '<g transform="translate(256 0) scale(-1 1)">' + wing + '</g>'
     + path("M128 12 L163 95 128 236 93 95Z")
     + path("M128 23 L159 95 128 218Z", SILVER, 0)
     + path("M128 65 L143 102 128 164 113 102Z", CYAN, 5))

# Three hooked silver orbiters around an open centre.
save("DancingBlades", ''.join(turn(a,
     path("M42 144 Q32 42 141 39 L124 76 Q75 65 42 144", CYAN)
     + path("M86 57 Q141 -10 222 62 L154 58 121 84Z")
     + path("M95 57 L165 41 206 54 152 54 121 79Z", SILVER, 0)) for a in [0,120,240])
     + '<g transform="translate(128 128)">' + path(spark, LIGHT) + '</g>')

# Repeated rising beats. Keep the lower right clear for the live stack count.
save("PerfectRhythm", path("M20 107 L128 16 236 107 181 107 128 71 75 107Z")
     + path("M128 22 L229 103 182 103 128 66Z", SILVER, 0)
     + path("M34 166 L128 98 222 166 173 166 128 140 83 166Z", CYAN)
     + path("M128 104 L128 135 82 162 47 162Z", LIGHT, 0)
     + path("M128 159 L162 196 128 235 94 196Z", WINE)
     + path("M128 176 L143 196 128 217 113 196Z", IVORY, 0))

# A volley of knife strokes under the final heavy X.
save("ThousandCuts",
     path("M16 157 L147 16 110 91Z M106 240 L238 97 205 167Z", CYAN)
     + path("M22 30 L112 87 129 103 232 22 161 132 233 226 127 158 18 237 94 130Z")
     + path("M39 219 L130 119 213 45 156 132 216 210 128 153Z", CYAN, 0)
     + path("M128 80 L140 115 176 128 140 141 128 176 116 141 80 128 116 115Z", LIGHT, 6))
