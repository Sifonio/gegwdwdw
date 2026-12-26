import os
import random
from PIL import Image

TILE_SIZE = 16
GAP = 2
COLS, ROWS = 16, 15
SHEET_W = COLS * (TILE_SIZE + GAP)
SHEET_H = ROWS * (TILE_SIZE + GAP)
STEP = 2  # 2x2 пикселя — фирменный масштаб пиксель-арта Terraria

def build_seamless_sheet(draw_cell_fn, seed=42):
    img = Image.new("RGBA", (SHEET_W, SHEET_H), (0, 0, 0, 0))
    rng = random.Random(seed)
    for r in range(ROWS):
        for c in range(COLS):
            tx = c * (TILE_SIZE + GAP)
            ty = r * (TILE_SIZE + GAP)
            draw_cell_fn(img, tx, ty, c, r, rng)
    return img

def put_2x2(img, x, y, color):
    for dy in range(STEP):
        for dx in range(STEP):
            img.putpixel((x + dx, y + dy), color)

# --- 1. ПЕПЕЛЬНАЯ ЗЕМЛЯ (AshenSoilTile) — без лишних внутренних полос ---
def draw_soil_cell(img, tx, ty, c, r, rng):
    palette = [
        (108, 102, 96, 255),   # базовый светло-пепельный грунт
        (122, 115, 108, 255),  # светлые комочки
        (92, 87, 82, 255),     # теневые комочки
        (134, 127, 120, 255),  # пепельные вкрапления
        (76, 72, 68, 255),     # глубокие точки
    ]
    for gy in range(8):
        for gx in range(8):
            roll = rng.random()
            if roll < 0.42:
                col = palette[0]
            elif roll < 0.65:
                col = palette[1]
            elif roll < 0.85:
                col = palette[2]
            elif roll < 0.94:
                col = palette[3]
            else:
                col = palette[4]
            put_2x2(img, tx + gx * STEP, ty + gy * STEP, col)

# --- 2. ПЕПЕЛЬНЫЙ КАМЕНЬ (AshenStoneTile) — крупные пласты и трещины (темнее земли) ---
def draw_stone_cell(img, tx, ty, c, r, rng):
    # Холодная тёмно-серая палитра, заметно темнее земли
    c_base = (58, 60, 66, 255)     # основная порода
    c_dark = (44, 46, 51, 255)     # нижние затенённые грани
    c_light = (78, 81, 88, 255)    # острые верхние сколы / блики
    c_crack = (26, 27, 31, 255)    # глубокие трещины

    # Рисуем 2–3 крупных горизонтально-смещённых пласта внутри 8x8,
    # чтобы текстура читалась как камень, а не как мелкое зерно земли
    split_y1 = rng.choice([2, 3])
    split_y2 = rng.choice([5, 6])
    crack_x1 = rng.randint(1, 6)
    crack_x2 = rng.randint(1, 6)

    for gy in range(8):
        for gx in range(8):
            # Трещины между пластами
            if gy == split_y1 and (gx == crack_x1 or abs(gx - crack_x1) == 1):
                col = c_crack
            elif gy == split_y2 and (gx == crack_x2 or abs(gx - crack_x2) == 1):
                col = c_crack
            # Светлая фаска сразу под трещиной (эффект объёма породы)
            elif gy == split_y1 + 1 and gx in (crack_x1 - 1, crack_x1, crack_x1 + 1):
                col = c_light
            # Глубокая тень над трещиной
            elif gy == split_y1 - 1 and rng.random() < 0.65:
                col = c_dark
            # Крупные цветовые пятна, а не одиночный шум
            elif (gx // 2 + gy // 2 + c + r) % 3 == 0:
                col = c_dark if rng.random() < 0.6 else c_base
            elif rng.random() < 0.14:
                col = c_light
            else:
                col = c_base

            put_2x2(img, tx + gx * STEP, ty + gy * STEP, col)

# --- 3. ПЕПЕЛЬНАЯ ТРАВА (AshenGrassTile) ---
def draw_grass_cell(img, tx, ty, c, r, rng):
    draw_soil_cell(img, tx, ty, c, r, rng)
    grass_palette = [
        (114, 116, 96, 255),
        (94, 96, 80, 255),
        (72, 74, 62, 255),
    ]
    for x in range(0, TILE_SIZE, STEP):
        depth = rng.choice([2, 4, 4, 6])
        for y in range(0, depth, STEP):
            if y == 0:
                col = grass_palette[0]
            elif y == depth - STEP:
                col = grass_palette[2]
            else:
                col = grass_palette[1]
            put_2x2(img, tx + x, ty + y, col)

# Генерация тайлсетов
soil = build_seamless_sheet(draw_soil_cell, seed=101)
soil.save("AshenSoilTile.png")
print("Обновлён: AshenSoilTile.png")

stone = build_seamless_sheet(draw_stone_cell, seed=202)
stone.save("AshenStoneTile.png")
print("Обновлён: AshenStoneTile.png")

grass = build_seamless_sheet(draw_grass_cell, seed=303)
grass.save("AshenGrassTile.png")
print("Обновлён: AshenGrassTile.png")

# Иконки предметов 16x16 (с тёмной обводкой только для инвентаря)
def save_item_icon(sheet, path):
    icon = sheet.crop((0, 0, TILE_SIZE, TILE_SIZE)).copy()
    px = icon.load()
    for y in range(TILE_SIZE):
        for x in range(TILE_SIZE):
            if x == 0 or y == 0 or x == TILE_SIZE - 1 or y == TILE_SIZE - 1:
                r, g, b, a = px[x, y]
                px[x, y] = (int(r * 0.45), int(g * 0.45), int(b * 0.45), 255)
    icon.save(path)

items_dir = os.path.join("..", "Items", "Placeable")
os.makedirs(items_dir, exist_ok=True)
save_item_icon(soil, os.path.join(items_dir, "AshenSoilItem.png"))
save_item_icon(stone, os.path.join(items_dir, "AshenStoneItem.png"))
save_item_icon(grass, os.path.join(items_dir, "AshenGrassItem.png"))
print("Иконки обновлены!")