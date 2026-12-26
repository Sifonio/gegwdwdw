import random
from PIL import Image, ImageDraw

# Стандартная сетка тайла Terraria: 16x15 блоков, каждый 16x16 + зазор 2px
COLS, ROWS = 16, 15
TILE, GAP = 16, 2
W = COLS * (TILE + GAP)
H = ROWS * (TILE + GAP)

def make_block_sheet(filename, base_rgb, variance=18, top_strip_rgb=None):
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = img.load()
    rng = random.Random(filename)

    for row in range(ROWS):
        for col in range(COLS):
            ox = col * (TILE + GAP)
            oy = row * (TILE + GAP)
            for y in range(TILE):
                for x in range(TILE):
                    if top_strip_rgb is not None and y < 5:
                        r, g, b = top_strip_rgb
                        d = rng.randint(-12, 12)
                    else:
                        r, g, b = base_rgb
                        d = rng.randint(-variance, variance)
                    px[ox + x, oy + y] = (
                        max(0, min(255, r + d)),
                        max(0, min(255, g + d)),
                        max(0, min(255, b + d)),
                        255
                    )
    img.save(filename)
    print(f"Создан: {filename}")

# 1. Пепельная земля (тёмно-серый с лёгким тёплым оттенком)
make_block_sheet("AshenSoilTile.png", (92, 88, 84), variance=16)

# 2. Пепельный камень (холодный серый, контрастнее)
make_block_sheet("AshenStoneTile.png", (64, 62, 68), variance=24)

# 3. Пепельная трава (земля + бледно-серо-болотная полоска сверху)
make_block_sheet("AshenGrassTile.png", (92, 88, 84), variance=14, top_strip_rgb=(122, 120, 98))