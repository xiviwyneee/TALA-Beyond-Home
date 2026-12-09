"""Draw Hiraya's utility rover and deployment frames on one 228 × 120 pixel grid."""
from math import cos, radians, sin
from pathlib import Path
import struct
import zlib

WIDTH, HEIGHT, FRAMES = 228, 120, 9
COLORS = {
    "ink": "221a2b", "rubber": "312638", "tread": "47384e", "rim": "705a71",
    "metal": "635369", "metal_lit": "998096", "shadow": "906777", "bone": "dbaca0",
    "ivory": "f3d5b8", "glint": "fff0cf", "brown": "8a443b", "rust": "b95638",
    "orange": "e48145", "sun": "ffb768", "glass_dark": "263e52", "glass": "3f6876",
    "glass_mid": "5d9499", "glass_lit": "95c0ba", "mint": "b7dfc0",
}
PALETTE = {key: bytes.fromhex(value) + bytes([255]) for key, value in COLORS.items()}


class Frame:
    def __init__(self, width=WIDTH, height=HEIGHT):
        self.width = width
        self.height = height
        self.pixels = bytearray(width * height * 4)

    def span(self, x, end, y, color):
        x = max(x, 0)
        end = min(end, self.width)
        if 0 <= y < self.height and end > x:
            start = (y * self.width + x) * 4
            self.pixels[start:start + (end - x) * 4] = PALETTE[color] * (end - x)

    def rect(self, color, x, y, w, h):
        for row in range(y, y + h):
            self.span(x, x + w, row, color)

    def poly(self, color, points):
        # Test pixel centers on each scanline so the authored edges are crisp.
        edges = list(zip(points, points[1:] + points[:1]))
        for y in range(max(0, int(min(p[1] for p in points))), min(self.height, int(max(p[1] for p in points)) + 1)):
            scan = y + .5
            hits = sorted(x1 + (scan - y1) * (x2 - x1) / (y2 - y1)
                          for (x1, y1), (x2, y2) in edges if min(y1, y2) <= scan < max(y1, y2))
            for left, right in zip(hits[::2], hits[1::2]):
                self.span(round(left), round(right), y, color)


def wheel(f, x, y):
    def ring(color, points):
        f.poly(color, [(x + dx, y + dy) for dx, dy in points])

    ring("ink", [(-8,-22),(8,-22),(8,-20),(15,-20),(20,-14),(20,-9),(23,-9),(23,8),
                 (20,8),(20,14),(14,20),(8,20),(8,22),(-8,22),(-8,20),(-15,20),(-21,13),
                 (-21,8),(-23,8),(-23,-8),(-21,-8),(-21,-14),(-15,-20),(-8,-20)])
    ring("rubber", [(-7,-19),(8,-19),(15,-16),(19,-8),(20,8),(16,14),(9,18),
                    (-8,19),(-15,15),(-19,7),(-20,-7),(-15,-15)])
    ring("tread", [(-19,-7),(-14,-16),(-8,-18),(7,-18),(14,-14),(9,-12),(-7,-13),
                   (-13,-9),(-14,8),(-10,14),(-14,14),(-19,7)])
    for dx, dy, w, h in [(-7,-19,4,3),(2,-19,4,3),(-18,-11,4,3),(-20,-3,4,3),
                         (-19,6,4,3),(14,-12,4,4),(16,-4,4,4),(16,5,3,4),(7,16,5,3)]:
        f.rect("rim" if dx < 0 and dy < -10 else "tread", x+dx, y+dy, w, h)
    ring("ink", [(-6,-12),(6,-12),(11,-7),(12,5),(6,11),(-6,11),(-11,5),(-11,-7)])
    ring("metal_lit", [(-5,-10),(5,-10),(9,-5),(9,5),(5,9),(-5,9),(-9,4),(-9,-4)])
    ring("metal", [(-9,2),(-4,5),(5,5),(9,0),(9,5),(5,9),(-5,9),(-9,4)])
    ring("rust", [(-4,-5),(4,-5),(6,-2),(6,3),(3,6),(-3,6),(-6,3),(-6,-2)])
    f.rect("sun", x-3, y-4, 6, 2)
    f.rect("orange", x-3, y-2, 6, 5)
    f.rect("brown", x-1, y, 2, 2)


def suspension(f):
    f.poly("ink", [(19,69),(207,69),(207,88),(196,98),(31,98),(19,90)])
    f.rect("metal", 23, 77, 181, 10)
    f.rect("metal_lit", 32, 78, 161, 2)
    f.rect("rubber", 24, 88, 179, 6)
    for x in (43,112,185):
        f.poly("ink", [(x-15,73),(x-10,70),(x+4,86),(x+5,96),(x-1,97)])
        f.poly("metal_lit", [(x-13,74),(x-10,73),(x+3,89),(x+3,93),(x,93)])
        for y in (77,81,85):
            f.rect("sun", x-14+(y-77), y, 6, 2)


def stabilizers(f, amount):
    for x, side in ((17,-1),(211,1)):
        f.rect("ink", x-5, 73, 10, 14)
        f.rect("rust", x-3, 74, 6, 10)
        f.rect("sun", x-3, 74, 6, 2)
        if amount == 0:
            f.rect("metal_lit", x-5, 83, 10, 2)
            continue
        y = 84 + round(23 * amount)
        foot = x + round(4 * amount) * side
        f.poly("ink", [(x-4,78),(x+4,78),(foot+4,y+1),(foot-4,y+1)])
        f.poly("metal_lit", [(x-2,80),(x+1,80),(foot+1,y+1),(foot-2,y+1)])
        f.rect("ink", foot-8, y, 17, 5)
        f.rect("orange", foot-7, y+1, 15, 2)


def cargo(f):
    f.poly("ink", [(7,47),(9,40),(16,36),(65,36),(72,41),(77,52),(77,72),(11,72),(6,65)])
    f.poly("shadow", [(9,47),(15,39),(65,39),(74,51),(74,69),(11,69),(9,64)])
    f.poly("ivory", [(10,47),(16,40),(65,40),(72,49),(72,65),(10,65)])
    f.rect("glint", 16, 40, 49, 2)
    for x, w in ((15,26),(43,24)):
        f.rect("ink", x, 47, w, 14)
        f.rect("orange", x+1, 48, w-2, 11)
        f.rect("sun", x+1, 48, w-2, 2)
        f.rect("rust", x+1, 56, w-2, 3)
        f.rect("ivory", x+5, 45, 2, 15)
        f.rect("ivory", x+w-7, 45, 2, 15)
        f.rect("rubber", x+10, 52, 7, 3)
        f.rect("sun", x+11, 52, 5, 1)


def cab(f):
    f.poly("ink", [(101,51),(110,46),(123,31),(140,25),(177,25),(191,34),(207,57),
                   (217,60),(223,67),(223,78),(213,86),(146,86),(132,80),(104,78)])
    f.poly("shadow", [(107,53),(125,34),(142,28),(176,28),(189,36),(203,57),(218,63),
                      (220,70),(220,77),(211,83),(148,83),(135,77),(107,76)])
    f.poly("ivory", [(109,55),(127,35),(143,29),(176,29),(187,36),(202,57),(217,63),
                     (218,72),(211,77),(150,78),(135,72),(109,73)])
    f.poly("rust", [(107,56),(126,35),(143,28),(176,28),(188,36),(185,38),(175,32),
                    (143,32),(129,38),(114,57)])
    f.poly("sun", [(125,35),(142,28),(173,28),(175,30),(142,30),(126,37)])
    f.poly("ink", [(126,47),(138,36),(160,36),(162,58),(121,58),(121,53)])
    f.poly("glass_dark", [(129,48),(139,38),(158,38),(159,55),(124,55)])
    f.poly("glass", [(130,47),(140,39),(156,39),(157,53),(126,53)])
    f.poly("glass_mid", [(143,39),(149,39),(137,53),(131,53)])
    f.poly("glass_lit", [(139,39),(143,39),(135,46),(132,46)])
    f.poly("ink", [(164,35),(176,35),(188,43),(199,58),(164,58)])
    f.poly("glass_dark", [(167,38),(176,38),(186,45),(195,55),(167,55)])
    f.poly("glass", [(168,39),(176,39),(185,46),(192,54),(168,54)])
    f.poly("glass_mid", [(175,40),(179,42),(169,51),(168,47)])
    f.poly("bone", [(113,61),(148,60),(151,76),(121,76),(113,72)])
    f.rect("shadow", 148, 60, 1, 15)
    f.rect("metal", 136, 63, 8, 2)
    f.poly("orange", [(154,62),(199,61),(215,65),(215,73),(197,74),(155,74)])
    f.poly("sun", [(155,62),(199,61),(213,65),(199,64),(156,65)])
    f.poly("rust", [(157,72),(199,70),(215,71),(212,76),(158,76)])
    f.rect("ink", 204, 64, 13, 5)
    f.rect("glint", 207, 65, 9, 2)
    f.rect("ink", 213, 73, 8, 6)
    f.rect("metal_lit", 215, 75, 6, 2)
    f.rect("rust", 119, 66, 12, 2)
    f.rect("mint", 120, 64, 7, 2)
    f.rect("glint", 146, 33, 12, 1)


def side_rail(f):
    f.poly("ink", [(8,64),(106,63),(129,66),(144,76),(162,76),(168,82),(156,89),
                   (132,86),(126,79),(13,83),(7,77)])
    f.poly("rust", [(10,66),(105,65),(128,69),(143,78),(159,78),(161,83),(154,86),
                    (134,84),(127,77),(14,80),(10,75)])
    f.poly("orange", [(10,66),(104,65),(128,68),(143,77),(155,77),(158,79),(143,80),
                      (126,72),(12,74),(10,72)])
    f.rect("sun", 13, 66, 92, 2)
    f.rect("brown", 13, 76, 9, 3)
    f.rect("glint", 13, 69, 6, 2)
    for x in (27,58,86,123):
        f.rect("brown", x, 70, 2, 2)
    for x in (43,112,185):
        f.poly("ink", [(x-24,82),(x-18,72),(x-9,66),(x+8,66),(x+19,72),(x+24,82),
                       (x+20,86),(x+15,76),(x+7,71),(x-8,71),(x-15,76),(x-20,86)])
        f.poly("orange", [(x-22,82),(x-16,73),(x-8,68),(x+7,68),(x+17,73),(x+22,82),
                          (x+20,83),(x+15,75),(x+7,70),(x-8,70),(x-15,75),(x-20,83)])
        f.rect("sun", x-7, 68, 13, 1)


def launcher(f, amount):
    # A short open cargo rail rises out of a keyed cradle behind the cab.
    f.poly("ink", [(70,57),(76,46),(83,41),(99,41),(110,49),(116,60),(73,62)])
    f.poly("metal", [(74,57),(79,48),(85,43),(98,43),(107,50),(112,57)])
    f.poly("rust", [(75,57),(79,50),(86,48),(102,49),(110,56),(109,59),(76,59)])
    f.rect("sun", 79, 55, 25, 2)
    f.rect("ink", 91, 54, 13, 6)
    f.rect("glass", 92, 55, 11, 3)
    f.rect("mint", 94, 56, 5, 1)
    angle = radians(-31 * amount)
    cx, cy = 84, 44

    def part(color, points):
        points = [(x * .76 if x > 0 else x, y) for x, y in points]
        f.poly(color, [(cx + x*cos(angle) - y*sin(angle), cy + x*sin(angle) + y*cos(angle)) for x, y in points])

    part("ink", [(-8,-5),(-4,-10),(25,-10),(29,-7),(47,-7),(47,-3),(43,-2),(40,4),
                 (47,4),(47,8),(20,8),(16,10),(-4,10),(-8,6)])
    part("shadow", [(-5,-4),(-3,-8),(25,-8),(29,-5),(45,-5),(45,-4),(41,-3),
                    (38,5),(45,5),(45,6),(20,6),(16,8),(-4,8),(-5,5)])
    part("ivory", [(-4,-5),(25,-7),(29,-4),(39,-4),(36,3),(19,4),(16,7),(-4,7)])
    part("orange", [(0,-6),(12,-6),(12,6),(0,6)])
    part("sun", [(0,-6),(12,-6),(12,-3),(0,-3)])
    part("metal", [(16,-5),(18,-5),(18,3),(16,3)])
    part("metal", [(21,-5),(23,-5),(23,3),(21,3)])
    part("rust", [(26,-4),(28,-4),(28,3),(26,3)])
    f.poly("ink", [(78,38),(84,35),(91,37),(94,43),(93,49),(88,53),(81,52),(77,47)])
    f.poly("rust", [(79,40),(84,37),(90,39),(92,44),(90,49),(85,51),(80,49),(78,45)])
    f.poly("sun", [(80,40),(84,38),(88,39),(89,41),(85,42),(81,44),(80,47),(79,45)])
    f.rect("metal_lit", 82, 43, 6, 4)
    f.rect("ivory", 83, 43, 3, 1)


def draw(step):
    f = Frame()
    suspension(f)
    for x in (43,112,185):
        wheel(f, x, 91)
    cargo(f)
    cab(f)
    side_rail(f)
    stabilizers(f, min(1, step / 4))
    launcher(f, max(0, (step - 3) / (FRAMES - 4)))
    return f


def chunk(name, payload):
    return struct.pack(">I", len(payload)) + name + payload + struct.pack(">I", zlib.crc32(name + payload))


def save_frames(path, frames):
    width, height = frames[0].width, frames[0].height
    stride = width * 4
    raw = b"".join(
        bytes([0]) + b"".join(frame.pixels[y * stride:(y + 1) * stride] for frame in frames)
        for y in range(height)
    )
    header = struct.pack(">IIBBBBB", width * len(frames), height, 8, 6, 0, 0, 0)
    path.write_bytes(
        bytes.fromhex("89504e470d0a1a0a") + chunk(b"IHDR", header)
        + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    )


if __name__ == "__main__":
    save_frames(Path(__file__).resolve().parents[1] / "Assets" / "Art" / "hiraya-rover.png",
                [draw(i) for i in range(FRAMES)])
