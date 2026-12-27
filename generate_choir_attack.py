#!/usr/bin/env python3
from math import cos, sin, tau, ceil, radians
from pathlib import Path
import struct
import zlib

PAD_X, PAD_Y = 28, 28
WIDTH, HEIGHT = 120 + PAD_X * 2, 105 + PAD_Y * 2

COLORS = {
    "ink": "110D23", "night": "1E1236", "shade": "2D1651",
    "fold": "452074", "iris": "602997", "silk": "8745BF", "rim": "B577DE",
    "iron": "222039", "steel": "444065", "edge": "726897",
    "violet": "8619EE", "flare": "C450FF", "light": "EC9BFF", "white": "FFF3FF",
    "bone": "F2DEFF", "lilac": "C3A3DD", "grey": "8766AC",
    "fog": "9C5DF24A", "vapor": "A467ED95", "thread": "D585FFCE",
    "aura": "8E25FC45", "veil": "532690C0", "mist": "7741BC92",
}


class Pixels:
    def __init__(self):
        self.data = [[(0, 0, 0, 0)] * WIDTH for _ in range(HEIGHT)]
        self.palette = {
            name: tuple(bytes.fromhex(rgb if len(rgb) == 8 else rgb + "FF"))
            for name, rgb in COLORS.items()
        }

    def put(self, x, y, name):
        x, y = round(x) + PAD_X, round(y) + PAD_Y
        if not (0 <= x < WIDTH and 0 <= y < HEIGHT):
            return
        src = self.palette[name]
        if src[3] == 255:
            self.data[y][x] = src
            return
        dst = self.data[y][x]
        a, b = src[3] * 255, dst[3] * (255 - src[3])
        if a + b:
            self.data[y][x] = tuple(
                (src[i] * a + dst[i] * b) // (a + b) for i in range(3)
            ) + ((a + b + 127) // 255,)

    def line(self, name, points, radius=0):
        brush = set()
        for (x, y), (u, v) in zip(points, points[1:]):
            steps = max(abs(u - x), abs(v - y), 1)
            for j in range(steps + 1):
                xx, yy = round(x + (u - x) * j / steps), round(y + (v - y) * j / steps)
                for i in range(-radius, radius + 1):
                    for k in range(-radius, radius + 1):
                        if i * i + k * k <= radius * radius:
                            brush.add((xx + i, yy + k))
        for x, y in brush:
            self.put(x, y, name)

    def shape(self, name, points, border=None):
        pts = list(points) + [points[0]]
        for y in range(min(b for _, b in pts), max(b for _, b in pts) + 1):
            cuts = sorted(
                x + (y - a) * (u - x) / (b - a)
                for (x, a), (u, b) in zip(pts, pts[1:])
                if min(a, b) <= y < max(a, b)
            )
            for left, right in zip(cuts[::2], cuts[1::2]):
                for x in range(ceil(left), ceil(right)):
                    self.put(x, y, name)
        self.line(border or name, pts)

    def star(self, x, y, col="light"):
        self.line("vapor", [(x - 1, y), (x + 1, y)])
        self.line("vapor", [(x, y - 1), (x, y + 1)])
        self.put(x, y, col)


def rot_pts(points, angle_deg, ox=0, oy=0, px=56, py=50):
    if angle_deg == 0 and ox == 0 and oy == 0:
        return points
    rad = radians(angle_deg)
    c, s = cos(rad), sin(rad)
    res = []
    for x, y in points:
        dx, dy = x - px, y - py
        res.append((round(px + dx * c - dy * s + ox), round(py + dx * s + dy * c + oy)))
    return res


def robes(p, t):
    k, m = round(2 * sin(t)), round(2 * cos(t))
    f, l = p.shape, p.line
    f('fog', [(53,54),(74,44),(94,45),(104,39+k),(115,40+k),(107,42+k),(100,49),(83,55),(107,55),(117,61+m),(105,59),(91,63),(71,60)])
    f('veil', [(49,44),(74,37),(84,42),(94,42),(102,37+k),(111,38+k),(104,39+k),(100,44),(90,49),(77,48),(91,54),(105,51),(115,54+m),(109,54+m),(99,58),(82,58),(68,51)])
    l('silk', [(82,43),(93,44),(102,39+k),(107,39+k)])
    f('mist', [(65,54),(88,59),(101,58),(111,61+m),(115,66+m),(106,62+m),(97,63),(105,69),(91,64),(82,65),(70,61)])
    f('veil', [(45,56),(46,75),(39,82+k),(41,87+k),(37,85),(37,76),(43,66),(46,59),(57,61),(63,82),(70,90+m),(65,88),(68,97+m),(59,87),(58,78),(50,72),(47,89),(42,94+k),(44,85)])
    f('fog', [(49,75),(60,80),(69,98+m),(62,96),(58,93),(53,85),(48,90)])
    f('night', [(51,34),(66,33),(75,36),(80,40),(86,40),(80,43),(87,46),(94,47),(86,49),(78,47),(84,51),(97,55),(89,56),(97,61),(86,60),(79,56),(84,64),(93,69+k),(85,68),(78,64),(80,69),(76,66),(69,60),(68,69),(76,77+m),(66,73),(60,66),(60,76),(64,85),(57,79),(52,69),(51,80),(46,87+k),(47,78),(44,72),(40,79),(38,83+k),(36,76),(40,64),(32,70+k),(32,64),(37,56),(34,57),(40,48),(37,48),(41,41),(39,40),(43,36)], 'ink')
    f('shade', [(46,40),(69,37),(78,41),(73,42),(83,46),(75,45),(85,52),(73,48),(80,56),(73,52),(75,60),(66,51),(62,61),(59,51),(56,62),(51,58),(48,69),(46,64),(38,73),(42,61),(34,66),(43,51),(38,54)])
    f('fold', [(60,42),(68,42),(78,46),(71,45),(81,52),(69,48),(65,45)])
    f('fold', [(62,44),(69,49),(72,56),(78,62),(69,56),(65,51)])
    f('iris', [(67,51),(74,58),(85,64+k),(77,62),(71,58)])
    f('shade', [(78,49),(85,52),(95,54),(90,55),(83,54)])
    l('silk', [(82,52),(90,54),(96,54)])
    l('iris', [(82,57),(87,59),(92,59)])
    f('fold', [(60,44),(58,58),(60,69),(55,61),(55,54)])
    f('shade', [(54,58),(56,68),(61,78+m),(56,74),(52,65)])
    l('iris', [(56,66),(59,74),(63,80+m)])
    f('fold', [(44,44),(56,42),(51,51),(42,53),(48,48),(41,50)])
    f('iris', [(39,48),(44,43),(51,43),(45,45)])
    f('fold', [(46,54),(41,64),(37,72),(38,64),(42,58)])
    f('iris', [(49,64),(47,73),(47,79),(44,73)])
    l('silk', [(38,57),(34,63),(33,67)])
    l('rim', [(37,76),(38,71),(41,67)])
    l('iris', [(39,76),(42,72),(41,79+k)])
    f('veil', [(51,70),(55,82),(63,91+m),(59,90),(64,97+m),(56,91),(53,85)])
    l('mist', [(51,78),(54,89),(58,92+m),(59,95+m)])
    l('mist', [(66,69),(72,78+k),(79,80+k),(82,84+k)])


def hood(p, t):
    f, l = p.shape, p.line
    a = round(2 * cos(t))
    f('shade', [(45,32),(43,29),(44,24),(48,19),(53,18),(60,14),(68,13),(73,14),(79,17+a),(73,16+a),(69,17),(78,21),(85,20+a),(91,23+a),(86,22+a),(80,25),(87,25),(82,28),(84,31),(76,30),(79,34),(71,33),(66,38),(57,41),(49,38)], 'ink')
    f('fold', [(44,27),(48,20),(54,19),(61,15),(68,14),(74,16),(69,15),(65,17),(69,19),(62,18),(57,20),(52,20),(49,23)])
    f('iris', [(53,19),(60,15),(65,15),(60,17),(65,17),(59,18)])
    f('fold', [(63,19),(72,20),(81,23),(85,22+a),(81,26),(78,26),(72,23)])
    l('silk', [(45,24),(49,20),(53,20),(59,16),(64,15),(68,15)])
    l('rim', [(44,28),(45,25),(47,22)])
    f('night', [(45,29),(47,24),(52,20),(59,19),(65,21),(72,26),(77,28),(71,30),(64,38),(53,38)], 'ink')
    f('ink', [(47,29),(54,21),(60,21),(69,27),(63,36),(58,39),(51,36)])
    l('iris', [(62,20),(68,22),(74,26),(79,28)])
    f('grey', [(51,27),(53,23),(57,21),(61,22),(64,25),(64,30),(61,35),(57,38),(53,34),(51,30)], 'ink')
    f('lilac', [(51,27),(54,23),(58,22),(62,24),(63,28),(61,34),(57,37),(53,33),(52,30)])
    f('bone', [(51,27),(54,23),(58,22),(61,24),(62,27),(60,33),(57,36),(53,32)])
    l('white', [(52,27),(54,24),(57,23)])
    l('ink', [(56,22),(56,24),(54,25),(54,26),(52,27)])
    l('shade', [(54,26),(55,27)])
    f('ink', [(51,28),(53,28),(55,30),(53,30),(51,29)])
    f('ink', [(58,30),(60,28),(63,27),(62,29),(60,30)])
    for side, x, y in [(-1, 51, 29), (1, 62, 28)]:
        pts = [(x + i * side, y - round(i * .18 + 1.1 * sin(i * .7 + t + side))) for i in range(10)]
        pts[0] = (x, y)
        p.line('fog', pts, 1)
        p.line('thread', pts[:-2])
        p.line('mist', pts[-3:])
    f('fold', [(39,40),(42,37),(48,35),(56,38),(60,40),(65,37),(73,35),(68,40),(61,44),(53,42),(46,41),(41,44)], 'ink')
    l('silk', [(40,40),(44,37),(49,36),(54,38)])
    l('iris', [(46,39),(51,39),(58,42)])
    l('silk', [(63,41),(68,38),(71,37)])
    l('ink', [(59,39),(59,42),(61,43),(63,42),(63,39)], 1)
    l('ink', [(61,43),(61,47)], 1)
    l('lilac', [(59,39),(59,42),(60,43),(62,43),(63,42),(63,39)])
    l('bone', [(61,43),(61,47)])


def scythe_and_hands(p, t, angle_deg=0, ox=0, oy=0):
    R = lambda pts: rot_pts(pts, angle_deg, ox, oy)
    f, l = p.shape, p.line

    # Древко и навершие
    l('ink', R([(12,22),(91,83)]), 2)
    l('iron', R([(12,22),(91,83)]), 1)
    l('steel', R([(13,22),(91,82)]))
    f('steel', R([(85,82),(89,77),(90,79),(94,80),(96,87),(88,85),(87,82)]), 'ink')
    f('night', R([(88,82),(91,80),(94,82),(95,86),(90,84)]))

    # Лезвие
    outer = [(3,50),(3,36),(5,28),(10,22),(16,16),(24,10),(33,6),(42,4),(52,4),(59,6),(65,10)]
    inner = [(4,52),(5,44),(7,38),(11,33),(16,28),(22,23),(31,17),(40,13),(49,10),(57,9),(65,10)]
    l('aura', R(inner), 3)
    f('iron', R(outer + inner[-2::-1]), 'ink')
    f('steel', R([(5,36),(8,26),(16,18),(23,14),(32,9),(41,6),(53,5),(60,7),(50,7),(39,9),(33,11),(21,17),(8,31)]))
    l('violet', R(inner), 1)
    l('flare', R(inner))
    l('white', R([(5,48),(7,40),(10,35),(15,29),(22,23),(30,18),(39,14),(50,10),(58,9),(63,10)]))

    # Гарда и аметист
    f('iron', R([(6,23),(10,19),(13,12),(17,9),(15,15),(16,20),(19,23),(24,24),(21,26),(20,29),(23,32),(18,30),(14,30),(13,34),(11,29),(10,26)]), 'ink')
    f('grey', R([(9,23),(13,17),(17,23),(13,29)]), 'night')
    f('violet', R([(10,23),(13,19),(16,23),(13,27)]))
    cx, cy = R([(13, 23)])[0]
    p.star(cx, cy, 'white')

    # Призрачные кисти на древке
    for hx, hy in R([(30, 36), (70, 67)]):
        pts = lambda *coords: [(hx + a, hy + b) for a, b in coords]
        p.shape('grey', pts((-5,-1),(-2,-5),(1,-4),(5,-1),(5,2),(2,5),(-1,4),(-4,2)), 'ink')
        p.line('lilac', pts((-4,0),(-1,2),(0,4)))
        for i in range(4):
            a, b = 2 * i - 3, i - 3
            path = pts((a+1,b),(a,b),(a-2,b+2),(a-2,b+4))
            p.line('lilac', path)
            p.line('bone', path[:3])


def draw_frame(index):
    t = tau * (index % 20) / 20
    p = Pixels()
    robes(p, t)
    hood(p, t)

    if index < 20:
        # 0..19: плавное парение (20 кадров)
        scythe_and_hands(p, t, angle_deg=0, ox=0, oy=0)
    elif index < 25:
        # 20..24: плавный замах (5 кадров)
        k = (index - 19) / 5.0
        scythe_and_hands(p, t, angle_deg=round(46 * k), ox=round(14 * k), oy=round(-10 * k))
    else:
        # 25..29: плавный удар косой (5 кадров)
        k = (index - 25) / 4.0
        angle = round(-10 + (-52 - (-10)) * k)
        ox = round(-3 + (-10 - (-3)) * k)
        oy = round(3 + (14 - 3) * k)
        scythe_and_hands(p, t, angle_deg=angle, ox=ox, oy=oy)

    return p.data


def encode_png(rows, scale=2):
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    header = struct.pack('>IIBBBBB', WIDTH * scale, len(rows) * scale, 8, 6, 0, 0, 0)
    stream = zlib.compressobj(9)
    blocks = []
    for row in rows:
        line = b'\0' + b''.join(bytes(pixel) * scale for pixel in row)
        blocks.append(stream.compress(line * scale))
    blocks.append(stream.flush())
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', header) + chunk(b'IDAT', b''.join(blocks)) + chunk(b'IEND', b'')


def main():
    out = Path("Content/NPCs/Bosses/ChoirOfWhispers/ChoirOfWhispers.png")
    rows = []
    for i in range(30):
        rows.extend(draw_frame(i))
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_bytes(encode_png(rows, scale=2))
    print(f"Обновлено: {out} ({WIDTH * 2} x {len(rows) * 2}, 30 кадров)")


if __name__ == "__main__":
    main()