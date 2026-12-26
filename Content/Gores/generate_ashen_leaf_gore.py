from PIL import Image

FRAME_W, FRAME_H = 16, 16
COLS, ROWS = 3, 8
STEP = 2  # масштаб 2x2 px Terraria

c_out   = (32, 35, 28, 255)    # тёмный контур
c_dark  = (90, 94, 78, 255)    # тень листа
c_base  = (118, 122, 102, 255) # основной цвет AshenLeafTile
c_light = (146, 150, 128, 255) # светлый блик

# 8 фаз наклона/поворота листа (сетка 8x8 -> 16x16 px)
SHAPES = [
    # Фаза 0: наклон влево
    [(2, 2, c_light), (3, 2, c_base), (3, 3, c_base), (4, 3, c_dark), (4, 4, c_dark)],
    # Фаза 1: почти горизонтально
    [(2, 3, c_light), (3, 3, c_base), (4, 3, c_base), (5, 3, c_dark), (3, 4, c_dark)],
    # Фаза 2: поворот ребром
    [(2, 3, c_base), (3, 3, c_light), (4, 3, c_base), (5, 3, c_dark)],
    # Фаза 3: наклон вправо
    [(4, 2, c_light), (5, 2, c_base), (3, 3, c_base), (4, 3, c_dark), (2, 4, c_dark)],
    # Фаза 4: вертикально вниз-вправо
    [(4, 2, c_light), (4, 3, c_base), (3, 3, c_base), (3, 4, c_dark), (3, 5, c_dark)],
    # Фаза 5: узкий поворот
    [(3, 2, c_light), (3, 3, c_base), (4, 4, c_dark), (4, 5, c_dark)],
    # Фаза 6: разворот обратно
    [(2, 4, c_dark), (3, 3, c_base), (4, 3, c_light), (5, 2, c_base)],
    # Фаза 7: горизонтально со смещением
    [(2, 3, c_dark), (3, 2, c_light), (4, 2, c_base), (5, 3, c_base), (4, 3, c_dark)],
]

def draw_2x2(img, x, y, col):
    for dy in range(STEP):
        for dx in range(STEP):
            img.putpixel((x + dx, y + dy), col)

sheet = Image.new("RGBA", (COLS * FRAME_W, ROWS * FRAME_H), (0, 0, 0, 0))

for col in range(COLS):
    for row in range(ROWS):
        tx = col * FRAME_W
        ty = row * FRAME_H

        grid = [[None for _ in range(8)] for _ in range(8)]
        pts = SHAPES[(row + col * 2) % len(SHAPES)]

        # Для 2-го и 3-го столбца немного меняем форму/размер листка
        for gx, gy, color in pts:
            if col == 1 and gx > 4:
                continue
            grid[gy][gx] = color
            if col == 2 and gy + 1 < 7 and grid[gy + 1][gx] is None:
                grid[gy + 1][gx] = c_dark

        # Добавляем тёмный контур вокруг листа
        final_grid = [[grid[y][x] for x in range(8)] for y in range(8)]
        for gy in range(8):
            for gx in range(8):
                if grid[gy][gx] is not None:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = gx + dx, gy + dy
                    if 0 <= nx < 8 and 0 <= ny < 8 and grid[ny][nx] is not None:
                        final_grid[gy][gx] = c_out
                        break

        for gy in range(8):
            for gx in range(8):
                if final_grid[gy][gx] is not None:
                    draw_2x2(sheet, tx + gx * STEP, ty + gy * STEP, final_grid[gy][gx])

sheet.save("AshenTreeLeaf.png")
print("Создан спрайтшит падающих листьев: AshenTreeLeaf.png")