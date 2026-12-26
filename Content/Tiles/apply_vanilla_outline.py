import os
import random
from PIL import Image

MASK_PATH = "vanilla_mask.png"

def apply_dirt_style_outline(tile_path, outline_rgb, seed=42):
    mask = Image.open(MASK_PATH).convert("RGBA")
    tex = Image.open(tile_path).convert("RGBA")

    if tex.size != mask.size:
        tex = tex.resize(mask.size, Image.NEAREST)

    m_px = mask.load()
    t_px = tex.load()
    w, h = mask.size

    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    o_px = out.load()

    rng = random.Random(seed)
    TILE_SIZE = 16
    GAP = 2
    STEP = 2  # 2x2 пикселя — масштаб Terraria
    COLS = (w + GAP) // (TILE_SIZE + GAP)
    ROWS = (h + GAP) // (TILE_SIZE + GAP)

    def is_dark_edge(pixels):
        # Проверяем, есть ли тёмная обводка в шаблоне ExampleBlock на этой стороне
        dark_count = 0
        for x, y in pixels:
            r, g, b, a = m_px[x, y]
            if a > 0 and (r + g + b) / 3.0 < 100:
                dark_count += 1
        return dark_count >= len(pixels) // 2

    for r in range(ROWS):
        for c in range(COLS):
            tx = c * (TILE_SIZE + GAP)
            ty = r * (TILE_SIZE + GAP)
            if tx + TILE_SIZE > w or ty + TILE_SIZE > h:
                continue

            # Пропускаем пустые ячейки шаблона
            if m_px[tx + 8, ty + 8][3] == 0:
                continue

            # Определяем, какие стороны ЭТОГО тайла открыты воздуху (по шаблону)
            open_top    = is_dark_edge([(tx + x, ty) for x in (4, 6, 8, 10)])
            open_bottom = is_dark_edge([(tx + x, ty + 15) for x in (4, 6, 8, 10)])
            open_left   = is_dark_edge([(tx, ty + y) for y in (4, 6, 8, 10)])
            open_right  = is_dark_edge([(tx + 15, ty + y) for y in (4, 6, 8, 10)])

            # Сетка 8x8 (каждая ячейка = 2x2 пикселя): 0 = пусто, 1 = текстура, 2 = обводка
            grid = [[1 for _ in range(8)] for _ in range(8)]

            # 1. Ставим чёрную обводку ТОЛЬКО на открытые стороны
            if open_top:
                for gx in range(8): grid[0][gx] = 2
            if open_bottom:
                for gx in range(8): grid[7][gx] = 2
            if open_left:
                for gy in range(8): grid[gy][0] = 2
            if open_right:
                for gy in range(8): grid[gy][7] = 2

            # 2. Добавляем "горбистости" (как у ванильной земли) только на открытых краях
            if open_top:
                for gx in (2, 5):
                    if rng.random() < 0.65:
                        grid[0][gx] = 0
                        grid[1][gx] = 2
            if open_bottom:
                for gx in (2, 5):
                    if rng.random() < 0.65:
                        grid[7][gx] = 0
                        grid[6][gx] = 2
            if open_left:
                for gy in (2, 5):
                    if rng.random() < 0.65:
                        grid[gy][0] = 0
                        grid[gy][1] = 2
            if open_right:
                for gy in (2, 5):
                    if rng.random() < 0.65:
                        grid[gy][7] = 0
                        grid[gy][6] = 2

            # 3. Скругляем внешние углы (как у ванильной земли)
            if open_top and open_left:
                grid[0][0] = 0; grid[1][1] = 2
            if open_top and open_right:
                grid[0][7] = 0; grid[1][6] = 2
            if open_bottom and open_left:
                grid[7][0] = 0; grid[6][1] = 2
            if open_bottom and open_right:
                grid[7][7] = 0; grid[6][6] = 2

            # 4. Переносим сетку 8x8 в финальный PNG
            for gy in range(8):
                for gx in range(8):
                    state = grid[gy][gx]
                    if state == 0:
                        continue
                    for dy in range(STEP):
                        for dx in range(STEP):
                            px = tx + gx * STEP + dx
                            py = ty + gy * STEP + dy
                            if state == 2:
                                o_px[px, py] = (*outline_rgb, 255)
                            else:
                                tr, tg, tb, ta = t_px[px, py]
                                o_px[px, py] = (tr, tg, tb, 255)

    out.save(tile_path)
    print(f"Готово (ванильная горбистость без внутренних швов): {tile_path}")

if not os.path.exists(MASK_PATH):
    print(f"Не найден {MASK_PATH}!")
else:
    apply_dirt_style_outline("AshenSoilTile.png", (18, 16, 15), seed=101)
    apply_dirt_style_outline("AshenStoneTile.png", (8, 9, 10), seed=202)
    apply_dirt_style_outline("AshenGrassTile.png", (18, 16, 15), seed=303)