"""Stage the Mars teaser from the standalone TALA basin and relay artwork. Requires Pillow."""

from pathlib import Path

from PIL import Image, ImageDraw


ART = Path(__file__).resolve().parents[1] / "Assets" / "Art"
GROUND = [(0, (31, 18, 27)), (34, (57, 32, 38)), (74, (87, 47, 42)),
          (113, (119, 62, 47)), (155, (155, 82, 53)), (196, (182, 105, 68)),
          (255, (226, 151, 100))]
METAL = [(0, (28, 21, 30)), (48, (55, 39, 47)), (97, (83, 63, 65)),
         (146, (117, 87, 82)), (196, (151, 117, 102)), (255, (205, 172, 144))]


def mix(a, b, t):
    return tuple(round(c + (d - c) * t) for c, d in zip(a, b))


def ramp(stops):
    result = []
    for (low, start), (high, stop) in zip(stops, stops[1:]):
        result.extend(mix(start, stop, (n - low) / (high - low)) for n in range(low, high))
    return [*result, stops[-1][1]]


def luminance(r, g, b):
    return (r * 2 + g * 5 + b) // 8


def terrain():
    frame = Image.new("RGB", (640, 360))
    draw = ImageDraw.Draw(frame)
    for y in range(0, 360, 3):
        color = mix((24, 17, 28), (121, 58, 45), min(1, (y / 260) ** 1.7))
        draw.rectangle((0, y, 639, y + 2), fill=color)
    for x, y in [(95, 63), (126, 87), (245, 39), (311, 61), (462, 30), (557, 74)]:
        draw.point((x, y), fill=(132, 103, 109))

    source = Image.open(ART / "medical-basin.png").convert("RGB").resize((640, 288), Image.Resampling.NEAREST)
    land = source.load()
    output = frame.load()
    colors = ramp(GROUND)
    for x in range(frame.width):
        # Start below the Earth in the lunar reference. Keep the original ridge silhouette.
        rim = next(y for y in range(83, 232)
                   if sum(luminance(*land[x, y + step]) > 34 for step in range(5)) >= 4)
        for y in range(rim, source.height):
            output[x, y + 72] = colors[luminance(*land[x, y])]
    return frame


def station(frame):
    image = Image.open(ART / "relay-valley.png").convert("RGB").crop((1763, 280, 2061, 500))
    # Coordinates on a 3× reference crop follow the existing equipment silhouette.
    outline = [(66,607),(67,530),(79,515),(136,511),(143,489),(200,487),(199,468),
               (203,399),(218,389),(249,389),(269,402),(271,414),(308,411),(325,384),
               (343,375),(573,375),(626,388),(633,405),(637,358),(632,356),(631,323),
               (652,319),(654,301),(670,291),(664,280),(636,276),(611,274),(568,278),
               (535,268),(519,250),(518,222),(532,183),(554,154),(583,124),(609,99),
               (594,87),(587,72),(590,60),(606,58),(621,69),(624,87),(662,65),
               (720,48),(750,40),(775,38),(791,44),(802,59),(807,78),(800,113),
               (784,147),(763,182),(744,204),(762,213),(773,239),(773,277),(780,287),
               (785,318),(797,319),(802,324),(802,353),(796,361),(795,497),(813,504),
               (827,486),(837,487),(840,501),(857,509),(862,519),(866,603),(300,611),(66,611)]
    mask = Image.new("L", image.size)
    cut = ImageDraw.Draw(mask)
    cut.polygon([(x // 3, y // 3) for x, y in outline], fill=255)
    # Break straight through the reflector rim so the missing segment reads in silhouette.
    torn = [(266, 26), (259, 29), (258, 33), (246, 37), (253, 42), (250, 46), (264, 50), (276, 41), (276, 21)]
    cut.polygon(torn, fill=0)

    colors = ramp(METAL)
    windows = [(181,531,266,563),(368,490,449,548),(453,491,534,547),
               (640,474,668,556),(755,537,797,609),(204,391,271,422)]
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            value = luminance(*pixels[x, y])
            if any(x1 <= x * 3 <= x2 and y1 <= y * 3 <= y2 for x1, y1, x2, y2 in windows):
                value = round(value * .43)
            pixels[x, y] = colors[value]
    face = ImageDraw.Draw(image)
    face.line([(265, 25), (258, 28), (257, 32), (245, 36), (252, 42), (249, 46), (262, 51)],
              fill=(151, 112, 90), width=2)
    face.rectangle((179, 169, 188, 175), fill=(52, 34, 38))
    face.rectangle((181, 170, 186, 173), fill=(236, 137, 61))
    face.rectangle((182, 170, 184, 171), fill=(255, 212, 132))

    placement = (345, 80)
    shadow = ImageDraw.Draw(frame)
    shadow.polygon([(362, 280), (626, 277), (639, 290), (583, 295), (368, 291)], fill=(54, 28, 32))
    frame.paste(image, placement, mask)
    cable = [(576, 164), (572, 170), (568, 173), (567, 180), (563, 185), (558, 186)]
    shadow.line(cable, fill=(34, 24, 31), width=4)
    shadow.line(cable, fill=(117, 69, 57), width=2)
    shadow.line([(558, 186), (555, 188)], fill=(148, 103, 77), width=1)


if __name__ == "__main__":
    view = terrain()
    station(view)
    view.save(ART / "mars-outpost.png", optimize=True)
