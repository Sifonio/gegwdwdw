import os
import random
from PIL import Image

COLS = 16
ROWS = 15
CELL = 16
PAD = 2
STRIDE = CELL + PAD
WIDTH = COLS * STRIDE   # 288
HEIGHT = ROWS * STRIDE  # 270

# Какие стороны кадра открыты воздуху: U (верх), D (низ), L (лево), R (право)
EXPOSED_SIDES = {}

# Ряд 0
EXPOSED_SIDES[(0, 0)] = {"L"}
for c in (1, 2, 3):
    EXPOSED_SIDES[(c, 0)] = {"U"}
EXPOSED_SIDES[(4, 0)] = {"R"}
EXPOSED_SIDES[(5, 0)] = {"L", "R"}
for c in (6, 7, 8):
    EXPOSED_SIDES[(c, 0)] = {"U", "L", "R"}
EXPOSED_SIDES[(9, 0)] = {"U", "D", "L"}
EXPOSED_SIDES[(10, 0)] = {"L"}
EXPOSED_SIDES[(11, 0)] = {"R"}
EXPOSED_SIDES[(12, 0)] = {"U", "D", "R"}

# Ряд 1
EXPOSED_SIDES[(0, 1)] = {"L"}
for c in (1, 2, 3):
    EXPOSED_SIDES[(c, 1)] = set()  # Центр (сплошная земля)
EXPOSED_SIDES[(4, 1)] = {"R"}
EXPOSED_SIDES[(5, 1)] = {"L", "R"}
EXPOSED_SIDES[(9, 1)] = {"U", "D", "L"}
EXPOSED_SIDES[(10, 1)] = {"L"}
EXPOSED_SIDES[(11, 1)] = {"R"}
EXPOSED_SIDES[(12, 1)] = {"U", "D", "R"}

# Ряд 2
EXPOSED_SIDES[(0, 2)] = {"L"}
for c in (1, 2, 3):
    EXPOSED_SIDES[(c, 2)] = {"D"}
EXPOSED_SIDES[(4, 2)] = {"R"}
EXPOSED_SIDES[(5, 2)] = {"L", "R"}
EXPOSED_SIDES[(9, 2)] = {"U", "D", "L"}
EXPOSED_SIDES[(10, 2)] = {"L"}
EXPOSED_SIDES[(11, 2)] = {"R"}
EXPOSED_SIDES[(12, 2)] = {"U", "D", "R"}

# Ряд 3 (верхние углы, нижний колпачок столба, одиночные блоки)
for c in (0, 2, 4):
    EXPOSED_SIDES[(c, 3)] = {"U", "L"}
for c in (1, 3, 5):
    EXPOSED_SIDES[(c, 3)] = {"U", "R"}
for c in (6, 7, 8):
    EXPOSED_SIDES[(c, 3)] = {"D", "L", "R"}
for c in (9, 10, 11, 12):
    EXPOSED_SIDES[(c, 3)] = {"U", "D", "L", "R"}

# Ряд 4 (нижние углы, горизонтальный мостик)
for c in (0, 2, 4):
    EXPOSED_SIDES[(c, 4)] = {"D", "L"}
for c in (1, 3, 5):
    EXPOSED_SIDES[(c, 4)] = {"D", "R"}
for c in (6, 7, 8):
    EXPOSED_SIDES[(c, 4)] = {"U", "D"}


def clamp(v):
    return max(0, min(255, int(v)))


def load_soil_base():
    """Берёт центральный 16x16 тайл из AshenSoilTile.png, чтобы земля совпала 1-в-1."""
    if os.path.exists("AshenSoilTile.png"):
        soil_sheet = Image.open("AshenSoilTile.png").convert("RGBA")
        if soil_sheet.width >= 34 and soil_sheet.height >= 34:
            tile = soil_sheet.crop((18, 18, 34, 34))
            px = tile.load()
            opaque = [px[x, y][:3] for y in range(16) for x in range(16) if px[x, y][3] > 200]
            if opaque:
                avg = tuple(sum(ch[i] for ch in opaque) // len(opaque) for i in range(3))
                for y in range(16):
                    for x in range(16):
                        if px[x, y][3] < 255:
                            px[x, y] = (*avg, 255)
                print("База земли взята из AshenSoilTile.png")
                return tile

    # Запасной вариант, если AshenSoilTile.png не найден в этой папке
    print("AshenSoilTile.png не найден рядом - сгенерирована стандартная пепельная земля")
    tile = Image.new("RGBA", (CELL, CELL))
    px = tile.load()
    rng = random.Random(42)
    palette = [
        (46, 39, 37, 255),
        (54, 46, 43, 255),
        (63, 54, 50, 255),
        (40, 34, 32, 255),
    ]
    for y in range(CELL):
        for x in range(CELL):
            px[x, y] = rng.choice(palette)
    return tile


def make_soil_variant(base_soil, rng):
    tile = base_soil.copy()
    if rng.random() < 0.5:
        tile = tile.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    if rng.random() < 0.5:
        tile = tile.transpose(Image.Transpose.FLIP_TOP_BOTTOM)

    # Небольшой циклический сдвиг, чтобы земля не казалась одинаковой
    ox = rng.randint(0, 15)
    oy = rng.randint(0, 15)
    shifted = Image.new("RGBA", (CELL, CELL))
    sp = shifted.load()
    tp = tile.load()
    for y in range(CELL):
        for x in range(CELL):
            sp[x, y] = tp[(x + ox) % CELL, (y + oy) % CELL]
    return shifted


def darken(rgba, factor):
    return (clamp(rgba[0] * factor), clamp(rgba[1] * factor), clamp(rgba[2] * factor), 255)


def apply_natural_edge_profile(cell, sides, seed):
    """Cut crisp 2px contours ONLY on air-facing edges of standard terrain frames.

    This is sprite framing, not terrain smoothing: block shape and collision
    are not changed. Connected sides and internal/merge frames stay opaque.
    No resampling, blur, or partially transparent pixels are used.
    """
    if not sides:
        return cell.copy()

    out = cell.copy()
    rng = random.Random(seed + 81031)
    profiles = {side: [0] * CELL for side in ("U", "D", "L", "R")}
    patterns = ((4, 6), (8,), (4, 10), (6,), (8, 10))
    for side in ("U", "D", "L", "R"):
        if side not in sides:
            continue
        for start in rng.choice(patterns):
            profiles[side][start] = 2
            profiles[side][start + 1] = 2

    # Trim only convex outside corners. Never cut a shared/internal corner.
    for vertical, horizontal, corner_x, corner_y in (
        ("U", "L", 0, 0), ("U", "R", CELL - 2, 0),
        ("D", "L", 0, CELL - 2), ("D", "R", CELL - 2, CELL - 2),
    ):
        if vertical in sides and horizontal in sides:
            for i in range(2):
                profiles[vertical][corner_x + i] = 2
                profiles[horizontal][corner_y + i] = 2

    visible = [[True] * CELL for _ in range(CELL)]
    px = out.load()
    for y in range(CELL):
        for x in range(CELL):
            visible[y][x] = (
                y >= profiles["U"][x] and y < CELL - profiles["D"][x]
                and x >= profiles["L"][y] and x < CELL - profiles["R"][y]
            )
            if not visible[y][x]:
                px[x, y] = (0, 0, 0, 0)

    # Keep the existing moss palette and interior texture, tracing a dark rim
    # around the new cutouts. Preserve a thicker bright green band under top cutouts.
    rim_dark = (30, 35, 28, 255)
    moss_mid = (66, 75, 57, 255)
    moss_light = (88, 97, 74, 255)
    for y in range(CELL):
        for x in range(CELL):
            if not visible[y][x]:
                continue
            beside_cutout = any(
                0 <= nx < CELL and 0 <= ny < CELL and not visible[ny][nx]
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))
            )
            if beside_cutout:
                px[x, y] = rim_dark
            elif "U" in sides and profiles["U"][x] > 0:
                offset = y - profiles["U"][x]
                if offset in (1, 2):
                    px[x, y] = moss_light
                elif offset == 3:
                    px[x, y] = moss_mid
    return out


def draw_grass_cell(base_soil, sides, seed):
    rng = random.Random(seed)
    cell = make_soil_variant(base_soil, rng)
    px = cell.load()

    # Мрачная палитра пепельно-болотной травы под фон и деревья
    rim_dark = (30, 35, 28, 255)
    moss_deep = (48, 56, 43, 255)
    moss_mid = (66, 75, 57, 255)
    moss_light = (88, 97, 74, 255)
    ash_speck = (106, 112, 92, 255)

    def paint_turf_pixel(x, y, dist, depth, edge):
        is_top = edge == "U"
        is_side = edge in ("L", "R")

        if dist == 0:
            # Наружный край: тёмный контур с редкими светлыми травинками
            if is_top and rng.random() < 0.35:
                px[x, y] = moss_mid
            else:
                px[x, y] = rim_dark
        elif dist == 1:
            if is_top:
                px[x, y] = ash_speck if rng.random() < 0.16 else moss_light
            elif is_side:
                px[x, y] = moss_light if rng.random() < 0.35 else moss_mid
            else:
                px[x, y] = moss_mid
        elif dist == 2 and is_top and dist < depth - 1:
            # Расширенный верхний светло-зеленый слой
            px[x, y] = moss_light
        elif dist == 3 and is_top and dist < depth - 1:
            # Плавный переход от самого зеленого слоя к среднему мху
            px[x, y] = moss_light if rng.random() < 0.45 else moss_mid
        elif dist < depth - 1:
            px[x, y] = moss_mid if rng.random() < 0.75 else moss_deep
        elif dist == depth - 1:
            px[x, y] = moss_deep
        elif dist == depth:
            # Мягкая тень на земле прямо под слоем травы
            px[x, y] = darken(px[x, y], 0.72)

    # Левый край
    if "L" in sides:
        for y in range(CELL):
            depth = 3 + rng.randint(0, 2)
            for d in range(depth + 1):
                if d < CELL:
                    paint_turf_pixel(d, y, d, depth, edge="L")

    # Правый край
    if "R" in sides:
        for y in range(CELL):
            depth = 3 + rng.randint(0, 2)
            for d in range(depth + 1):
                x = CELL - 1 - d
                if x >= 0:
                    paint_turf_pixel(x, y, d, depth, edge="R")

    # Нижний край (тонкий свисающий мох/корешки)
    if "D" in sides:
        for x in range(CELL):
            depth = 2 + rng.randint(0, 1)
            for d in range(depth + 1):
                y = CELL - 1 - d
                if y >= 0:
                    paint_turf_pixel(x, y, d, depth, edge="D")

    # Верхний край (основной густой слой пепельной травы - рисуем поверх боковых)
    if "U" in sides:
        for x in range(CELL):
            depth = 5 + rng.randint(0, 2)
            if rng.random() < 0.25:
                depth += 1  # Небольшие свисающие пучки мха
            for d in range(depth + 1):
                if d < CELL:
                    paint_turf_pixel(x, d, d, depth, edge="U")

    return apply_natural_edge_profile(cell, sides, seed)


def build_grass_sheet():
    base_soil = load_soil_base()
    sheet = Image.new("RGBA", (WIDTH, HEIGHT), (0, 0, 0, 0))

    for r in range(ROWS):
        for c in range(COLS):
            sides = EXPOSED_SIDES.get((c, r), set())
            cell = draw_grass_cell(base_soil, sides, seed=r * 131 + c * 17 + 7)
            sheet.paste(cell, (c * STRIDE, r * STRIDE))

    sheet.save("AshenGrassTile.png")
    print("Saved AshenGrassTile.png (288x270): crisp natural outer edges, intact internal frames.")


if __name__ == "__main__":
    build_grass_sheet()