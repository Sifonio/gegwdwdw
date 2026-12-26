import os
import random
from PIL import Image

STEP = 2  # масштаб 2x2 px Terraria

WOOD_OUTLINE = (26, 22, 20, 255)
LEAF_OUTLINE = (28, 32, 24, 255)

def clamp(v):
    return max(0, min(255, int(v)))

def put_2x2(img, tx, ty, gx, gy, color):
    x0 = tx + gx * STEP
    y0 = ty + gy * STEP
    for dy in range(STEP):
        for dx in range(STEP):
            img.putpixel((x0 + dx, y0 + dy), color)

def shade_color(rgba, mult):
    r, g, b, a = rgba
    return (clamp(r * mult), clamp(g * mult), clamp(b * mult), a)

def draw_outline_and_fill(img, tx, ty, w_cells, h_cells, wood_grid, leaf_grid, wood_px, leaf_px):
    # 1. Ствол и ветки (задний слой)
    for gy in range(h_cells):
        for gx in range(w_cells):
            cell = wood_grid[gy][gx]
            if cell is None:
                continue
            if cell == "out":
                put_2x2(img, tx, ty, gx, gy, WOOD_OUTLINE)
            else:
                base = wood_px[(gx * STEP) % 16, (gy * STEP) % 16]
                put_2x2(img, tx, ty, gx, gy, shade_color(base, cell))

    # 2. Тёмный контур вокруг плакучей листвы
    for gy in range(h_cells):
        for gx in range(w_cells):
            if leaf_grid[gy][gx] is not None:
                continue
            has_neighbor = False
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = gx + dx, gy + dy
                if 0 <= nx < w_cells and 0 <= ny < h_cells and leaf_grid[ny][nx] is not None:
                    has_neighbor = True
                    break
            if has_neighbor:
                put_2x2(img, tx, ty, gx, gy, LEAF_OUTLINE)

    # 3. Заполнение листвой из AshenLeafTile с объёмной тенью
    for gy in range(h_cells):
        for gx in range(w_cells):
            shade = leaf_grid[gy][gx]
            if shade is None:
                continue
            base = leaf_px[(gx * STEP) % 16, (gy * STEP) % 16]
            put_2x2(img, tx, ty, gx, gy, shade_color(base, shade))

# --- ГЕНЕРАЦИЯ УВЕЛИЧЕННОЙ ПЛАКУЧЕЙ ШАПКИ (3 кадра по 156x156 px, 1.5x) ---
def generate_weeping_tops(wood_bark, leaf_tile):
    frame_w, frame_h = 156, 156
    gap = 2
    gw, gh = frame_w // STEP, frame_h // STEP  # сетка 78x78

    sheet = Image.new("RGBA", ((frame_w + gap) * 3, frame_h), (0, 0, 0, 0))
    w_px = wood_bark.load()
    l_px = leaf_tile.load()

    for frame in range(3):
        rng = random.Random(900 + frame * 53)
        wood_grid = [[None for _ in range(gw)] for _ in range(gh)]
        leaf_grid = [[None for _ in range(gw)] for _ in range(gh)]

        # Продолжение ствола строго 16 px (8 ячеек по центру, gx=35..42)
        for gy in range(30, gh):
            for gx in range(35, 43):
                if gx == 35 or gx == 42:
                    wood_grid[gy][gx] = "out"
                else:
                    t = min(1.0, max(0.0, (gy - 33) / 27.0))
                    wood_grid[gy][gx] = 0.68 + 0.30 * t

        # Развилки под куполом
        for dy in range(8):
            lx = 35 - dy
            rx = 42 + dy
            by = 34 - dy // 2
            wood_grid[by][lx] = 0.72
            wood_grid[by + 1][lx] = "out"
            wood_grid[by][rx] = 0.72
            wood_grid[by + 1][rx] = "out"

        # Верхний густой купол (увеличен в 1.5 раза)
        puff_shift = (frame - 1) * 1.8
        blobs = [
            (38.5, 21.0, 23.2, 15.0),               # центральный купол
            (38.5 + puff_shift, 12.8, 15.8, 8.7),   # макушка
            (20.5, 24.8, 12.8, 11.2),               # левое плечо
            (56.5, 24.8, 12.8, 11.2),               # правое плечо
            (14.5, 30.8, 7.2, 7.8),                 # левый свес
            (62.5, 30.8, 7.2, 7.8),                 # правый свес
        ]

        for gy in range(3, 44):
            for gx in range(4, gw - 4):
                inside = False
                for cx, cy, rx, ry in blobs:
                    dist = ((gx - cx) / rx) ** 2 + ((gy - cy) / ry) ** 2
                    if dist <= 1.0 + rng.uniform(-0.08, 0.08):
                        inside = True
                        break
                if inside:
                    vert_shade = 1.16 - 0.32 * max(0.0, min(1.0, (gy - 6) / 33.0))
                    noise = rng.uniform(-0.07, 0.07)
                    leaf_grid[gy][gx] = vert_shade + noise

        # Свисающие плакучие пряди (увеличены по длине и количеству)
        strands = []

        # Левая штора
        x = 9 + rng.randint(0, 1)
        while x <= 32:
            width = 2 if rng.random() < 0.70 else 1
            dist_from_edge = x - 9
            max_len = 54 + int(dist_from_edge * 0.72)
            bottom_y = min(73, rng.randint(max_len - 7, max_len + 5))
            strands.append((x, width, bottom_y))
            x += width + rng.choice([1, 2])

        # Короткие передние пряди поверх ствола
        for cx in (35, 38, 41):
            if rng.random() < 0.85:
                strands.append((cx, 1 if rng.random() < 0.45 else 2, rng.randint(40, 52)))

        # Правая штора
        x = 45 + rng.randint(0, 1)
        while x <= 67:
            width = 2 if rng.random() < 0.70 else 1
            dist_from_edge = 67 - x
            max_len = 54 + int(dist_from_edge * 0.72)
            bottom_y = min(73, rng.randint(max_len - 7, max_len + 5))
            strands.append((x, width, bottom_y))
            x += width + rng.choice([1, 2])

        # Рисуем пряди с мягким изгибом и заострёнными кончиками
        for sx, width, bottom_y in strands:
            cur_x = sx
            start_y = rng.randint(26, 32)
            for gy in range(start_y, bottom_y + 1):
                if gy > start_y + 7 and rng.random() < 0.14:
                    cur_x += rng.choice([-1, 1])
                    cur_x = max(5, min(gw - 6, cur_x))

                cur_w = 1 if (bottom_y - gy) <= 5 else width
                for dx in range(cur_w):
                    gx = cur_x + dx
                    if 3 <= gx < gw - 3 and gy < gh - 2:
                        t = (gy - start_y) / max(1.0, (bottom_y - start_y))
                        edge_hi = 0.08 if dx == 0 else -0.10
                        leaf_grid[gy][gx] = 0.94 - 0.16 * t + edge_hi + rng.uniform(-0.05, 0.05)

        tx = frame * (frame_w + gap)
        draw_outline_and_fill(sheet, tx, 0, gw, gh, wood_grid, leaf_grid, w_px, l_px)

    sheet.save("AshenTree_Tops.png")
    print("Обновлён: AshenTree_Tops.png (увеличенная плакучая крона 474x156)")

# --- БОКОВЫЕ ВЕТКИ (оставляем 40x40 px — стандарт движка Terraria) ---
def generate_weeping_branches(wood_bark, leaf_tile):
    frame_w, frame_h = 40, 40
    gap = 2
    gw, gh = frame_w // STEP, frame_h // STEP

    sheet = Image.new("RGBA", ((frame_w + gap) * 2, (frame_h + gap) * 3), (0, 0, 0, 0))
    w_px = wood_bark.load()
    l_px = leaf_tile.load()

    for row in range(3):
        for col in range(2):
            rng = random.Random(1400 + row * 41 + col * 19)
            wood_grid = [[None for _ in range(gw)] for _ in range(gh)]
            leaf_grid = [[None for _ in range(gw)] for _ in range(gh)]

            def map_x(gx):
                return gx if col == 0 else (gw - 1 - gx)

            branch_len = rng.randint(8, 10)
            for step in range(branch_len):
                gx = 19 - step
                gy = 9 - (step // 4)
                mx = map_x(gx)
                wood_grid[gy][mx] = 0.92
                wood_grid[gy + 1][mx] = 0.78
                if gy - 1 >= 0:
                    wood_grid[gy - 1][mx] = "out"
                if gy + 2 < gh:
                    wood_grid[gy + 2][mx] = "out"

            cap_cx = 11.5
            cap_cy = 7.0
            for gy in range(3, 11):
                for gx in range(5, 17):
                    dist = ((gx - cap_cx) / 5.5) ** 2 + ((gy - cap_cy) / 3.4) ** 2
                    if dist <= 1.0 + rng.uniform(-0.1, 0.1):
                        shade = 1.12 - 0.25 * ((gy - 3) / 8.0) + rng.uniform(-0.06, 0.06)
                        leaf_grid[gy][map_x(gx)] = shade

            strand_xs = [6, 9, 12, 15]
            for i, sx in enumerate(strand_xs):
                if i == 3 and rng.random() < 0.4:
                    continue
                bottom_y = rng.randint(14, 18) if i in (1, 2) else rng.randint(12, 16)
                width = 2 if (i == 1 and rng.random() < 0.6) else 1
                for gy in range(8, bottom_y + 1):
                    cur_w = 1 if (bottom_y - gy) <= 2 else width
                    for dx in range(cur_w):
                        gx = sx + dx
                        if 2 <= gx <= 17 and gy < gh - 1:
                            t = (gy - 8) / max(1.0, (bottom_y - 8))
                            leaf_grid[gy][map_x(gx)] = 0.96 - 0.18 * t + rng.uniform(-0.06, 0.06)

            tx = col * (frame_w + gap)
            ty = row * (frame_h + gap)
            draw_outline_and_fill(sheet, tx, ty, gw, gh, wood_grid, leaf_grid, w_px, l_px)

    sheet.save("AshenTree_Branches.png")
    print("Обновлён: AshenTree_Branches.png (84x126)")

if __name__ == "__main__":
    if not os.path.exists("AshenWoodTile.png") or not os.path.exists("AshenLeafTile.png"):
        print("Запусти скрипт из папки gegwdwdw\\Content\\Tiles\\ рядом с AshenWoodTile.png и AshenLeafTile.png!")
    else:
        wood_tile = Image.open("AshenWoodTile.png").convert("RGBA").crop((18, 18, 34, 34))
        wood_bark = wood_tile.transpose(Image.ROTATE_90)
        leaf_tile = Image.open("AshenLeafTile.png").convert("RGBA").crop((18, 18, 34, 34))

        generate_weeping_tops(wood_bark, leaf_tile)
        generate_weeping_branches(wood_bark, leaf_tile)