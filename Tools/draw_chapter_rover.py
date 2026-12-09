"""Author the Chapter 1 rover parts and regolith using the prologue's pixel palette."""
from pathlib import Path
from random import Random
import struct
import zlib

from draw_rover import Frame, PALETTE, save_frames, wheel


ART = Path(__file__).resolve().parents[1] / "Assets" / "Art"
PALETTE.update({
    "shell": bytes.fromhex("f9dfc9ff"),
    "trim": bytes.fromhex("ceacb0ff"),
    "engine": bytes.fromhex("58445fff"),
    "window": bytes.fromhex("315766ff"),
    "window_shade": bytes.fromhex("293849ff"),
    "window_rim": bytes.fromhex("6e9196ff"),
    "window_lit": bytes.fromhex("98c2baff"),
    "soil": bytes.fromhex("4c3c61ff"),
    "soil_shade": bytes.fromhex("423353ff"),
    "soil_dark": bytes.fromhex("372b47ff"),
    "soil_stone": bytes.fromhex("584668ff"),
    "soil_lit": bytes.fromhex("665475ff"),
    "soil_grain": bytes.fromhex("796583ff"),
})


def rgba_png(path):
    """Read the existing, non-interlaced 8-bit RGBA crew atlas."""
    data = path.read_bytes()
    width, height, depth, color, _, _, interlace = struct.unpack_from(">IIBBBBB", data, 16)
    if (depth, color, interlace) != (8, 6, 0):
        raise ValueError(f"Expected a non-interlaced, 8-bit RGBA PNG: {path}")
    chunks = bytearray()
    offset = 8
    while offset < len(data):
        size, tag = struct.unpack_from(">I4s", data, offset)
        if tag == b"IDAT":
            chunks.extend(data[offset + 8:offset + 8 + size])
        offset += size + 12
    packed = zlib.decompress(chunks)
    result = Frame(width, height)
    stride = width * 4
    prior = bytearray(stride)
    for y in range(height):
        start = (stride + 1) * y
        operation = packed[start]
        row = bytearray(packed[start + 1:start + 1 + stride])
        if operation:
            for i in range(stride):
                a = row[i - 4] if i >= 4 else 0
                b = prior[i]
                c = prior[i - 4] if i >= 4 else 0
                if operation == 1:
                    prediction = a
                elif operation == 2:
                    prediction = b
                elif operation == 3:
                    prediction = (a + b) // 2
                elif operation == 4:
                    da, db, dc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
                    prediction = a if da <= db and da <= dc else b if db <= dc else c
                else:
                    raise ValueError(f"Unsupported PNG row filter: {operation}")
                row[i] = (row[i] + prediction) % 256
        result.pixels[y * stride:(y + 1) * stride] = row
        prior = row
    return result


def helmet(atlas, bounds, width, height):
    """Resize the existing head art, simplifying color while retaining crisp alpha."""
    sprite = Frame(width, height)
    left, top, right, bottom = bounds
    taps = (.21, .5, .79)
    for y in range(height):
        for x in range(width):
            samples = []
            for dy in taps:
                for dx in taps:
                    sx = left + int((x + dx) * (right - left) / width)
                    sy = top + int((y + dy) * (bottom - top) / height)
                    p = 4 * (sy * atlas.width + sx)
                    if atlas.pixels[p + 3] >= 180:
                        samples.append(atlas.pixels[p:p + 3])
            if len(samples) < 5:
                continue
            pixel = [min(255, 8 * round(sum(tap[channel] for tap in samples) / (8 * len(samples))))
                     for channel in range(3)]
            p = 4 * (y * width + x)
            sprite.pixels[p:p + 4] = bytes([*pixel, 255])
    return sprite


def glazing(frame, crew):
    rear = [(115,20), (152,20), (152,55), (111,55), (111,26)]
    front = [(159,20), (175,20), (187,27), (202,50), (202,55), (159,55)]
    for shape in (rear, front):
        frame.poly("ink", [(x + (-2 if x < 156 else 1), y - 1) for x, y in shape])
        frame.poly("window", shape)
    frame.poly("window_shade", [(111,46),(151,42),(151,55),(111,55)])
    frame.poly("window_shade", [(159,45),(195,45),(201,53),(201,55),(159,55)])
    frame.poly("window_rim", [(112,26),(116,21),(151,21),(151,24),(117,24),(112,31)])
    frame.poly("window_rim", [(160,21),(175,21),(185,26),(199,49),(196,47),
                               (183,29),(174,24),(160,24)])
    frame.poly("glass_mid", [(114,33),(121,24),(130,24),(114,44)])
    frame.poly("glass_mid", [(163,34),(172,24),(178,25),(163,43)])
    if crew is not None:
        sinag, tala = crew
        mask = Frame(frame.width, frame.height)
        mask.poly("ivory", rear)
        mask.poly("ivory", front)
        place(frame, sinag, 113, 27, sinag.width, sinag.height, mask=mask)
        place(frame, tala, 155, 17, tala.width, tala.height, mask=mask)
    frame.rect("window_lit", 116, 21, 11, 1)
    frame.rect("window_lit", 161, 21, 8, 1)
    frame.rect("ink", 108, 56, 94, 2)


def body(crew=None):
    f = Frame(228, 94)
    # A single armored sill ties the original medical truck proportions to the chassis mounts.
    f.poly("ink", [(7,57),(94,57),(98,26),(105,12),(119,7),(172,7),(190,14),(214,49),
                   (224,56),(224,78),(213,88),(170,89),(154,85),(73,86),(61,89),(17,88),(7,77)])
    f.poly("engine", [(9,68),(216,68),(221,75),(211,85),(170,86),(153,82),(75,83),
                      (59,86),(18,85),(11,78)])
    f.poly("trim", [(11,59),(94,59),(101,56),(103,27),(109,15),(120,10),(172,10),
                    (188,17),(211,50),(221,59),(220,69),(206,77),(15,77),(10,70)])
    f.poly("shell", [(14,60),(97,60),(106,55),(106,28),(112,17),(122,12),(171,12),
                     (185,18),(208,52),(218,58),(217,69),(202,73),(14,73)])
    f.poly("orange", [(102,31),(106,18),(113,13),(122,10),(169,10),(179,12),(173,15),
                      (123,15),(115,19),(108,33)])
    f.poly("glint", [(123,11),(164,11),(168,13),(124,13),(117,16),(114,16)])
    f.rect("ink", 124, 5, 37, 4)
    f.rect("metal_lit", 127, 5, 28, 1)
    glazing(f, crew)
    f.poly("metal", [(105,58),(107,58),(107,73),(147,77),(152,77),(153,61),
                     (156,61),(155,79),(148,80),(105,75)])
    f.rect("ink", 113, 61, 12, 5)
    f.rect("trim", 115, 62, 8, 1)
    f.rect("ink", 160, 61, 11, 5)
    f.rect("trim", 162, 62, 7, 1)
    f.poly("shell", [(210,52),(218,56),(220,65),(208,67),(200,63),(200,58)])
    f.poly("metal", [(13,61),(100,61),(99,68),(14,68)])
    f.rect("window_rim", 17, 63, 75, 2)
    f.rect("window_lit", 18, 63, 9, 1)
    f.rect("ink", 12, 69, 88, 2)
    f.rect("orange", 16, 71, 84, 3)
    f.rect("engine", 77, 75, 75, 6)
    f.rect("metal_lit", 80, 76, 70, 1)
    for x in (82, 89, 136, 143):
        f.rect("rubber", x, 78, 3, 2)

    # The battery locker sits inside the bed and leaves a rear saddle for the launcher.
    f.poly("ink", [(10,44),(16,39),(58,39),(65,43),(65,58),(60,64),(11,64)])
    f.poly("rim", [(13,44),(18,41),(57,41),(62,44),(62,57),(57,61),(13,61)])
    f.rect("shell", 16, 44, 43, 4)
    f.rect("orange", 16, 48, 43, 10)
    f.rect("rust", 16, 55, 43, 3)
    f.rect("glint", 19, 43, 28, 1)
    for x in (19, 54):
        f.rect("ink", x - 2, 42, 5, 17)
        f.rect("trim", x - 1, 43, 3, 13)
    f.rect("ink", 31, 49, 13, 6)
    f.rect("glass_dark", 32, 50, 11, 4)
    f.rect("mint", 34, 51, 7, 2)

    for x in (42, 185):
        f.poly("ink", [(x-29,86),(x-25,77),(x-19,69),(x-11,65),(x+11,65),(x+19,69),
                       (x+25,77),(x+29,86),(x+23,89),(x+18,79),(x+10,74),(x-10,74),
                       (x-18,79),(x-23,89)])
        f.poly("rust", [(x-26,85),(x-22,77),(x-17,71),(x-10,67),(x+10,67),(x+17,71),
                        (x+22,77),(x+26,85),(x+24,86),(x+18,77),(x+10,72),(x-10,72),
                        (x-18,77),(x-24,86)])
        f.poly("orange", [(x-24,83),(x-20,77),(x-16,72),(x-10,68),(x+10,68),(x+16,72),
                          (x+19,76),(x+16,76),(x+9,71),(x-9,71),(x-17,77),(x-22,83)])
        f.rect("sun", x-7, 68, 14, 1)
        f.rect("metal_lit", x-23, 83, 2, 2)
    f.poly("ink", [(208,57),(223,57),(223,67),(211,68),(207,64)])
    f.rect("ivory", 211, 59, 9, 5)
    f.rect("glint", 212, 59, 7, 2)
    f.rect("rust", 9, 62, 4, 5)
    f.rect("orange", 9, 63, 3, 2)
    return f


def rail():
    f = Frame(76, 32)
    # Pivot (14,16), muzzle (74,16). The open jaw's face is the muzzle plane.
    f.poly("ink", [(1,11),(7,5),(18,4),(23,7),(42,7),(46,10),(74,10),(74,14),
                   (68,14),(65,19),(74,19),(74,23),(42,23),(38,27),(8,27),(2,23)])
    f.poly("shadow", [(3,12),(8,7),(17,6),(23,9),(41,9),(45,12),(71,12),
                      (66,14),(61,21),(71,21),(41,21),(37,25),(9,25),(4,22)])
    f.poly("ivory", [(8,9),(16,8),(23,11),(43,11),(49,13),(65,13),(60,20),
                     (41,20),(37,23),(8,23)])
    f.rect("rust", 17, 9, 9, 15)
    f.rect("orange", 17, 9, 9, 9)
    f.rect("sun", 18, 9, 7, 2)
    for x in (31, 36, 53):
        f.rect("metal", x, 12, 2, 7)
    f.rect("orange", 42, 11, 5, 11)
    f.poly("ink", [(7,11),(13,8),(19,10),(22,15),(21,20),(16,24),(10,23),(6,19)])
    f.poly("rust", [(9,12),(13,10),(18,11),(20,15),(19,20),(15,22),(10,21),(8,17)])
    f.poly("sun", [(9,13),(13,11),(17,12),(17,14),(13,14),(10,17),(9,17)])
    f.rect("metal_lit", 12, 15, 5, 4)
    f.rect("ivory", 13, 15, 3, 1)
    return f


def battery():
    f = Frame(24, 24)
    f.poly("ink", [(1,8),(5,8),(5,4),(18,4),(18,7),(22,8),(23,12),(22,16),
                   (18,17),(18,20),(5,20),(5,16),(1,16)])
    f.poly("ivory", [(6,6),(17,6),(17,9),(21,9),(21,15),(17,15),(17,18),(6,18),
                     (6,15),(3,15),(3,9),(6,9)])
    f.rect("orange", 5, 7, 3, 10)
    f.rect("rust", 17, 7, 3, 10)
    f.rect("sun", 6, 7, 2, 3)
    f.rect("glass_dark", 9, 9, 6, 6)
    f.rect("mint", 10, 11, 4, 2)
    f.rect("shadow", 8, 16, 8, 2)
    return f


def regolith():
    f = Frame(192, 128)
    f.rect("soil", 0, 0, f.width, f.height)
    rng = Random(2726)
    for layer in range(67):
        x, y = rng.randrange(f.width), rng.randrange(f.height)
        width, height = rng.randrange(8, 43), rng.randrange(3, 12)
        for dx in (-f.width, 0, f.width):
            for dy in (-f.height, 0, f.height):
                a, b = x + dx, y + dy
                bevel = [(a,b),(a+width//5,b-height//2),(a+width//2,b-height),(a+width,b-height//2),
                         (a+width-width//8,b+height//3),(a+width//3,b+height//2)]
                f.poly(("soil_shade", "soil_shade", "soil_stone")[layer % 3], bevel)
                if layer % 5 == 0:
                    f.rect("soil_dark", a + width // 4, b + height // 2, max(2, width // 4), 1)
    for _ in range(440):
        x, y = rng.randrange(f.width), rng.randrange(f.height)
        tint = rng.choice(("soil_stone", "soil_dark", "soil_lit", "soil_grain"))
        for dx in (-f.width, 0):
            f.rect(tint, x + dx, y, rng.randrange(1, 4), 1)
    return f


def place(target, source, left, top, width, height, darken=False, mask=None):
    for y in range(height):
        for x in range(width):
            if not (0 <= left + x < target.width and 0 <= top + y < target.height):
                continue
            p = 4 * ((y * source.height // height) * source.width + x * source.width // width)
            if source.pixels[p + 3] == 0:
                continue
            q = 4 * ((top + y) * target.width + left + x)
            if mask is not None and mask.pixels[q + 3] == 0:
                continue
            color = source.pixels[p:p + 4]
            if darken:
                color = bytes([int(component * .55) for component in color[:3]] + [255])
            target.pixels[q:q + 4] = color


def story(chassis, tyre, cargo_rail):
    f = Frame(228, 120)
    for hub in (42, 185):
        place(f, tyre, hub - 25, 56, 57, 57, darken=True)
    for hub in (42, 185):
        f.rect("ink", hub - 4, 66, 8, 22)
        f.rect("metal_lit", hub - 2, 66, 4, 19)
        f.rect("orange", hub - 3, 68, 6, 8)
        place(f, tyre, hub - 29, 58, 58, 58)
    place(f, chassis, 0, 4, 228, 73)
    f.poly("ink", [(42,14),(49,10),(81,50),(73,55)])
    f.poly("metal_lit", [(45,14),(49,13),(78,50),(74,52)])
    f.poly("rust", [(63,33),(67,30),(78,48),(74,50)])
    place(f, cargo_rail, 29, -3, 84, 36)
    return f


if __name__ == "__main__":
    tyre = Frame(48, 48)
    wheel(tyre, 24, 24)
    atlas = rgba_png(ART / "chapter-crew.png")
    sinag = helmet(atlas, (524, 94, 834, 357), 33, 28)
    tala = helmet(atlas, (86, 42, 410, 330), 44, 39)
    chassis, cargo_rail = body((sinag, tala)), rail()
    for name, frame in (
        ("chapter-rover-body", chassis), ("chapter-rover-wheel", tyre),
        ("chapter-cargo-rail", cargo_rail), ("chapter-battery", battery()),
        ("chapter-regolith", regolith()),
        ("chapter-rover-story", story(body(), tyre, cargo_rail)),
    ):
        save_frames(ART / f"{name}.png", [frame])
