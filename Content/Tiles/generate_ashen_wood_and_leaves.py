import os
import random
from PIL import Image

MASK_PATH = "vanilla_mask.png"
TILE_SIZE = 16
GAP = 2
STEP = 2  # масштаб 2x2 px Terraria

def put_2x2(img, x, y, color):
    for dy in range(STEP):
        for dx in range(STEP):
            img.putpixel((x + dx, y + dy), color)

def build_textured_sheet(draw_cell_fn, outline_rgb, bumpy_edges=False, seed=42):
    mask = Image.open(MASK_PATH).convert("RGBA")
    m_px = mask.load()
    w, h = mask.size

    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    rng = random.Random(seed)
    cols = (w + GAP) // (TILE_SIZE + GAP)
    rows = (h + GAP) // (TILE_SIZE + GAP)

    def is_dark_edge(pixels):
        dark_count = 0
        for x, y in pixels:
            r, g, b, a = m_px[x, y]
            if a > 0 and (r + g + b) / 3.0 < 100:
                dark_count += 1
        return dark_count >= len(pixels) // 2

    for r in range(rows):
        for c in range(cols):
            tx = c * (TILE_SIZE + GAP)
            ty = r * (TILE_SIZE + GAP)
            if tx + TILE_SIZE > w or ty + TILE_SIZE > h:
                continue
            if m_px[tx + 8, ty + 8][3] == 0:
                continue

            open_top    = is_dark_edge([(tx + x, ty) for x in (4, 6, 8, 10)])
            open_bottom = is_dark_edge([(tx + x, ty + 15) for x in (4, 6, 8, 10)])
            open_left   = is_dark_edge([(tx, ty + y) for y in (4, 6, 8, 10)])
            open_right  = is_dark_edge([(tx + 15, ty + y) for y in (4, 6, 8, 10)])

            colors = draw_cell_fn(c, r, rng)
            state = [[1 for _ in range(8)] for _ in range(8)]

            if open_top:
                for gx in range(8): state[0][gx] = 2
            if open_bottom:
                for gx in range(8): state[7][gx] = 2
            if open_left:
                for gy in range(8): state[gy][0] = 2
            if open_right:
                for gy in range(8): state[gy][7] = 2

            if bumpy_edges:
                if open_top:
                    for gx in (2, 5):
                        if rng.random() < 0.7:
                            state[0][gx] = 0; state[1][gx] = 2
                if open_bottom:
                    for gx in (2, 5):
                        if rng.random() < 0.7:
                            state[7][gx] = 0; state[6][gx] = 2
                if open_left:
                    for gy in (2, 5):
                        if rng.random() < 0.7:
                            state[gy][0] = 0; state[gy][1] = 2
                if open_right:
                    for gy in (2, 5):
                        if rng.random() < 0.7:
                            state[gy][7] = 0; state[gy][6] = 2

            if open_top and open_left:
                state[0][0] = 0; state[1][1] = 2
            if open_top and open_right:
                state[0][7] = 0; state[1][6] = 2
            if open_bottom and open_left:
                state[7][0] = 0; state[6][1] = 2
            if open_bottom and open_right:
                state[7][7] = 0; state[6][6] = 2

            for gy in range(8):
                for gx in range(8):
                    st = state[gy][gx]
                    if st == 0:
                        continue
                    col = (*outline_rgb, 255) if st == 2 else colors[gy][gx]
                    put_2x2(out, tx + gx * STEP, ty + gy * STEP, col)

    return out

# --- 1. ПЕПЕЛЬНАЯ ДРЕВЕСИНА (длинные горизонтальные волокна, без "кирпичей") ---
def draw_wood_cell(c, r, rng):
    c_base  = (96, 84, 76, 255)    # основной пепельно-коричневый
    c_dark  = (75, 65, 58, 255)    # тёмные древесные волокна
    c_deep  = (58, 50, 45, 255)    # глубокая бороздка волокна
    c_light = (116, 103, 93, 255)  # светлые прожилки

    # Задаём базовый тон по строкам, чтобы волокна тянулись горизонтально
    row_tones = [c_light, c_base, c_dark, c_base, c_deep, c_light, c_base, c_dark]
    grid = [[row_tones[gy] for _ in range(8)] for gy in range(8)]

    # Добавляем естественную волнистость и перерывы в волокнах
    for gy in range(8):
        for gx in range(8):
            roll = rng.random()
            if gy == 4:
                # Мягкая линия между досками (не сплошной чёрный шов)
                grid[gy][gx] = c_deep if roll < 0.7 else c_dark
            elif roll < 0.25:
                grid[gy][gx] = c_dark
            elif roll < 0.40:
                grid[gy][gx] = c_light
            elif roll < 0.55:
                grid[gy][gx] = c_base

    # Изредка добавляем небольшой древесный сучок (1 на несколько тайлов)
    if rng.random() < 0.3:
        kx = rng.randint(1, 5)
        ky = rng.choice([1, 2, 5, 6])
        grid[ky][kx] = c_deep
        grid[ky][kx + 1] = c_dark
        if ky > 0:
            grid[ky - 1][kx] = c_light

    return grid

# --- 2. ПЕПЕЛЬНАЯ ЛИСТВА (чуть светлее, пушистые кластеры) ---
def draw_leaf_cell(c, r, rng):
    c_base  = (118, 122, 102, 255) # основной светлый пыльно-оливковый
    c_light = (146, 150, 128, 255) # яркие верхушки листьев
    c_dark  = (90, 94, 78, 255)    # тень внутри пучков
    c_deep  = (66, 69, 56, 255)    # глубокие просветы

    grid = [[c_dark for _ in range(8)] for _ in range(8)]

    for gy in range(8):
        for gx in range(8):
            if rng.random() < 0.30:
                grid[gy][gx] = c_deep

    for _ in range(6):
        cx = rng.randint(1, 6)
        cy = rng.randint(1, 6)
        grid[cy][cx] = c_base
        grid[cy - 1][cx] = c_light
        grid[cy][cx - 1] = c_light if rng.random() < 0.65 else c_base
        grid[cy][cx + 1] = c_base
        grid[cy + 1][cx] = c_dark

    return grid

def save_item_icon(sheet, path):
    tx = 1 * (TILE_SIZE + GAP)
    ty = 1 * (TILE_SIZE + GAP)
    icon = sheet.crop((tx, ty, tx + TILE_SIZE, ty + TILE_SIZE)).copy()
    px = icon.load()
    for y in range(TILE_SIZE):
        for x in range(TILE_SIZE):
            if x == 0 or y == 0 or x == TILE_SIZE - 1 or y == TILE_SIZE - 1:
                r, g, b, a = px[x, y]
                px[x, y] = (int(r * 0.35), int(g * 0.35), int(b * 0.35), 255)
    icon.save(path)
    print(f"Создана иконка: {path}")

if not os.path.exists(MASK_PATH):
    print(f"Не найден {MASK_PATH}! Запусти скрипт из gegwdwdw\\Content\\Tiles\\")
else:
    wood = build_textured_sheet(draw_wood_cell, outline_rgb=(26, 22, 20), bumpy_edges=False, seed=701)
    wood.save("AshenWoodTile.png")
    print("Обновлён: AshenWoodTile.png")

    leaf = build_textured_sheet(draw_leaf_cell, outline_rgb=(32, 35, 28), bumpy_edges=True, seed=802)
    leaf.save("AshenLeafTile.png")
    print("Обновлён: AshenLeafTile.png")

    items_dir = os.path.join("..", "Items", "Placeable")
    os.makedirs(items_dir, exist_ok=True)
    save_item_icon(wood, os.path.join(items_dir, "AshenWoodItem.png"))
    save_item_icon(leaf, os.path.join(items_dir, "AshenLeafItem.png"))