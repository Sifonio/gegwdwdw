import os
import random
from PIL import Image

CELL = 32
GAP = 4
COLS, ROWS = 13, 5
SHEET_W = COLS * (CELL + GAP)
SHEET_H = ROWS * (CELL + GAP)
STEP = 2  # масштаб 2x2 px
GRID_N = CELL // STEP  # 16x16 кластеров в одной ячейке 32x32

def put_2x2(img, x, y, color):
    for dy in range(STEP):
        for dx in range(STEP):
            img.putpixel((x + dx, y + dy), color)

# Точная карта открытых сторон стандартной сетки стен Terraria 13x5
def get_open_sides(c, r):
    top = bottom = left = right = False

    # Основные стороны (по 3 варианта каждой)
    if r == 0 and c in (1, 2, 3):
        top = True
    elif r == 2 and c in (1, 2, 3):
        bottom = True
    elif c == 0 and r in (0, 1, 2):
        left = True
    elif c == 4 and r in (0, 1, 2):
        right = True

    # Углы (строки 3 и 4)
    elif r == 3 and c in (0, 2, 4):
        top = left = True
    elif r == 3 and c in (1, 3, 5):
        top = right = True
    elif r == 4 and c in (0, 2, 4):
        bottom = left = True
    elif r == 4 and c in (1, 3, 5):
        bottom = right = True

    # Тонкие полосы (шириной в 1 блок) и одиночная стена
    elif c == 5 and r in (0, 1, 2):
        left = right = True
    elif r == 3 and c in (6, 7, 8):
        top = bottom = True
    elif r == 3 and c in (9, 10, 11):
        top = bottom = left = right = True

    return top, bottom, left, right

# Накладываем ванильные "горбатые" и слегка затемнённые края на открытые стороны стены
def apply_wall_edges(grid, c, r, edge_col, rng):
    open_top, open_bottom, open_left, open_right = get_open_sides(c, r)

    if open_top:
        for gx in range(GRID_N):
            depth = 2 if rng.random() < 0.45 else 1
            for d in range(depth):
                grid[d][gx] = None
            grid[depth][gx] = edge_col

    if open_bottom:
        for gx in range(GRID_N):
            depth = 2 if rng.random() < 0.45 else 1
            for d in range(depth):
                grid[GRID_N - 1 - d][gx] = None
            grid[GRID_N - 1 - depth][gx] = edge_col

    if open_left:
        for gy in range(GRID_N):
            depth = 2 if rng.random() < 0.45 else 1
            for d in range(depth):
                grid[gy][d] = None
            if grid[gy][depth] is not None:
                grid[gy][depth] = edge_col

    if open_right:
        for gy in range(GRID_N):
            depth = 2 if rng.random() < 0.45 else 1
            for d in range(depth):
                grid[gy][GRID_N - 1 - d] = None
            if grid[gy][GRID_N - 1 - depth] is not None:
                grid[gy][GRID_N - 1 - depth] = edge_col

def build_wall_sheet(draw_cell_fn, seed=42):
    img = Image.new("RGBA", (SHEET_W, SHEET_H), (0, 0, 0, 0))
    rng = random.Random(seed)
    for r in range(ROWS):
        for c in range(COLS):
            tx = c * (CELL + GAP)
            ty = r * (CELL + GAP)
            grid = draw_cell_fn(c, r, rng)
            for gy in range(GRID_N):
                for gx in range(GRID_N):
                    if grid[gy][gx] is not None:
                        put_2x2(img, tx + gx * STEP, ty + gy * STEP, grid[gy][gx])
    return img

# --- 1. СТЕНА ИЗ ПЕПЕЛЬНОЙ ЗЕМЛИ (крупные мягкие комки, как у ванильной земли) ---
def draw_soil_wall_cell(c, r, rng):
    c_base = (68, 64, 61, 255)      # основной тон
    c_dark = (54, 51, 48, 255)      # тёмные комки
    c_deep = (44, 41, 39, 255)      # глубокие вкрапления
    c_light = (80, 76, 72, 255)     # мягкие светлые пятна
    c_edge = (38, 36, 34, 255)      # затемнённый край

    grid = [[c_base for _ in range(GRID_N)] for _ in range(GRID_N)]

    for _ in range(14):
        bx = rng.randint(0, GRID_N - 3)
        by = rng.randint(0, GRID_N - 3)
        bw = rng.choice([2, 3])
        bh = rng.choice([2, 3])
        col = rng.choice([c_dark, c_dark, c_light])
        for dy in range(bh):
            for dx in range(bw):
                if rng.random() < 0.8:
                    grid[by + dy][bx + dx] = col

    for _ in range(8):
        px = rng.randint(1, GRID_N - 2)
        py = rng.randint(1, GRID_N - 2)
        grid[py][px] = c_deep

    apply_wall_edges(grid, c, r, c_edge, rng)
    return grid

# --- 2. СТЕНА ИЗ ПЕПЕЛЬНОГО КАМНЯ (пласты + горбатые края) ---
def draw_stone_wall_cell(c, r, rng):
    c_base = (40, 41, 46, 255)
    c_dark = (30, 31, 35, 255)
    c_light = (52, 54, 60, 255)
    c_crack = (20, 21, 24, 255)
    c_edge = (22, 23, 27, 255)

    grid = [[c_base for _ in range(GRID_N)] for _ in range(GRID_N)]

    for _ in range(10):
        bx = rng.randint(0, GRID_N - 4)
        by = rng.randint(0, GRID_N - 3)
        bw = rng.choice([3, 4])
        bh = rng.choice([2, 3])
        col = c_dark if rng.random() < 0.65 else c_light
        for dy in range(bh):
            for dx in range(bw):
                grid[by + dy][bx + dx] = col

    for _ in range(3):
        cy = rng.randint(2, GRID_N - 3)
        cx = rng.randint(1, GRID_N - 5)
        length = rng.randint(2, 4)
        for dx in range(length):
            grid[cy][cx + dx] = c_crack
            if cy + 1 < GRID_N and rng.random() < 0.6:
                grid[cy + 1][cx + dx] = c_light

    apply_wall_edges(grid, c, r, c_edge, rng)
    return grid

def save_wall_icon(sheet, path):
    # Берём центр из сплошной ячейки (c=1, r=1)
    tx = 1 * (CELL + GAP) + 4
    ty = 1 * (CELL + GAP) + 4
    icon = sheet.crop((tx, ty, tx + 24, ty + 24)).copy()
    px = icon.load()
    for y in range(24):
        for x in range(24):
            if x < 2 or y < 2 or x >= 22 or y >= 22:
                r, g, b, a = px[x, y]
                if a > 0:
                    px[x, y] = (int(r * 0.45), int(g * 0.45), int(b * 0.45), 255)
    icon.save(path)
    print(f"Обновлена иконка: {path}")

soil_wall = build_wall_sheet(draw_soil_wall_cell, seed=501)
soil_wall.save("AshenSoilWall.png")
print("Обновлён: AshenSoilWall.png")

stone_wall = build_wall_sheet(draw_stone_wall_cell, seed=602)
stone_wall.save("AshenStoneWall.png")
print("Обновлён: AshenStoneWall.png")

items_dir = os.path.join("..", "Items", "Placeable")
os.makedirs(items_dir, exist_ok=True)
save_wall_icon(soil_wall, os.path.join(items_dir, "AshenSoilWallItem.png"))
save_wall_icon(stone_wall, os.path.join(items_dir, "AshenStoneWallItem.png"))