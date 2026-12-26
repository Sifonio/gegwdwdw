import io
import os
import urllib.request
from PIL import Image

BASE_URL = "https://raw.githubusercontent.com/tModLoader/tModLoader/1.4.4/ExampleMod/Content/"

def download_png(rel_path):
    url = BASE_URL + rel_path
    with urllib.request.urlopen(url, timeout=15) as resp:
        return Image.open(io.BytesIO(resp.read())).convert("RGBA")

def lerp(a, b, t):
    return int(a + (b - a) * t)

def lerp_rgb(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return (lerp(c1[0], c2[0], t), lerp(c1[1], c2[1], t), lerp(c1[2], c2[2], t))

# --- ЧАСТЬ 1: ГРЯЗНАЯ ЗАГРЯЗНЁННАЯ ВОДА ---
def recolor_polluted_water(img):
    w, h = img.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    src = img.load()
    dst = out.load()

    c_deep = (38, 44, 35)    # глубокая мутная вода
    c_mid  = (74, 82, 64)    # грязный серо-болотный тон
    c_foam = (138, 142, 122) # мутная пепельная пена и блики

    for y in range(h):
        for x in range(w):
            r, g, b, a = src[x, y]
            if a == 0:
                continue
            lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
            if lum < 0.55:
                nr, ng, nb = lerp_rgb(c_deep, c_mid, lum / 0.55)
            else:
                nr, ng, nb = lerp_rgb(c_mid, c_foam, (lum - 0.55) / 0.45)
            dst[x, y] = (nr, ng, nb, a)
    return out

def generate_water_textures():
    biomes_dir = os.path.join("..", "Biomes")
    os.makedirs(biomes_dir, exist_ok=True)

    water_files = [
        ("Biomes/ExampleWaterStyle.png", "AshenWaterStyle.png"),
        ("Biomes/ExampleWaterStyle_Block.png", "AshenWaterStyle_Block.png"),
        ("Biomes/ExampleWaterStyle_Slope.png", "AshenWaterStyle_Slope.png"),
        ("Biomes/ExampleWaterfallStyle.png", "AshenWaterfallStyle.png"),
    ]

    last_water = None
    for remote, local in water_files:
        out_path = os.path.join(biomes_dir, local)
        try:
            tpl = download_png(remote)
            res = recolor_polluted_water(tpl)
            res.save(out_path)
            if local == "AshenWaterStyle_Block.png":
                last_water = res
            print(f"Создано: {out_path}")
        except Exception as e:
            print(f"Не удалось скачать {remote} ({e}), создаю запасной вариант...")
            fallback = last_water if last_water is not None else Image.new("RGBA", (32, 32), (74, 82, 64, 210))
            fallback.save(out_path)

# --- ЧАСТЬ 2: ДЕРЕВО ИЗ ТВОИХ ТЕКСТУР AshenWoodTile И AshenLeafTile ---
def avg_chroma_and_lum(img):
    px = img.load()
    w, h = img.size
    cr = cg = cb = lum_sum = count = 0.0
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 128:
                continue
            lum = (r + g + b) / 3.0
            if lum < 65:  # пропускаем тёмную обводку
                continue
            s = r + g + b + 1.0
            cr += r / s
            cg += g / s
            cb += b / s
            lum_sum += lum
            count += 1
    if count == 0:
        return (0.33, 0.33, 0.33), 128.0
    return (cr / count, cg / count, cb / count), (lum_sum / count)

def chroma_dist(rgb, target_chroma):
    r, g, b = rgb
    s = r + g + b + 1.0
    return ((r / s - target_chroma[0]) ** 2 +
            (g / s - target_chroma[1]) ** 2 +
            (b / s - target_chroma[2]) ** 2)

def apply_tile_texture(template, wood_sample, leaf_sample, mode, trunk_info, top_info):
    w, h = template.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    t_px = template.load()
    o_px = out.load()
    w_px = wood_sample.load()
    l_px = leaf_sample.load()

    trunk_chroma, trunk_lum = trunk_info
    top_chroma, top_lum = top_info

    wood_outline = (26, 22, 20)
    leaf_outline = (28, 32, 24)

    for y in range(h):
        for x in range(w):
            r, g, b, a = t_px[x, y]
            if a < 128:
                continue
            lum = (r + g + b) / 3.0

            if mode == "wood":
                is_wood = True
            elif mode == "leaf":
                is_wood = False
            else:
                # Автоматически отличаем ветки/ствол от листвы по цвету шаблона
                is_wood = chroma_dist((r, g, b), trunk_chroma) < chroma_dist((r, g, b), top_chroma)

            if lum < 65:
                outline = wood_outline if is_wood else leaf_outline
                o_px[x, y] = (*outline, 255)
                continue

            if is_wood:
                sr, sg, sb, _ = w_px[x % 16, y % 16]
                ref_lum = trunk_lum
            else:
                sr, sg, sb, _ = l_px[x % 16, y % 16]
                ref_lum = top_lum

            # Сохраняем объёмную тень ванильного дерева, не искажая твою палитру
            shade = max(0.68, min(1.25, 0.72 + 0.35 * (lum / max(ref_lum, 1.0))))
            o_px[x, y] = (
                min(255, int(sr * shade)),
                min(255, int(sg * shade)),
                min(255, int(sb * shade)),
                255
            )
    return out

def generate_tree_textures():
    if not os.path.exists("AshenWoodTile.png") or not os.path.exists("AshenLeafTile.png"):
        print("Запусти скрипт из папки gegwdwdw\\Content\\Tiles\\ рядом с AshenWoodTile.png и AshenLeafTile.png!")
        return

    # Берём внутренний сплошной тайл 16x16 (c=1, r=1) — оригиналы НЕ изменяются
    wood_tile = Image.open("AshenWoodTile.png").convert("RGBA").crop((18, 18, 34, 34))
    # Поворачиваем волокна древесины вертикально под ствол дерева
    wood_bark = wood_tile.transpose(Image.ROTATE_90)
    leaf_tile = Image.open("AshenLeafTile.png").convert("RGBA").crop((18, 18, 34, 34))

    tpl_trunk = download_png("Tiles/Plants/ExampleTree.png")
    tpl_tops = download_png("Tiles/Plants/ExampleTree_Tops.png")
    tpl_branches = download_png("Tiles/Plants/ExampleTree_Branches.png")
    tpl_sapling = download_png("Tiles/Plants/ExampleSapling.png")

    trunk_info = avg_chroma_and_lum(tpl_trunk)
    top_info = avg_chroma_and_lum(tpl_tops)

    apply_tile_texture(tpl_trunk, wood_bark, leaf_tile, "wood", trunk_info, top_info).save("AshenTree.png")
    print("Создано: AshenTree.png")

    apply_tile_texture(tpl_tops, wood_bark, leaf_tile, "leaf", trunk_info, top_info).save("AshenTree_Tops.png")
    print("Создано: AshenTree_Tops.png")

    apply_tile_texture(tpl_branches, wood_bark, leaf_tile, "mixed", trunk_info, top_info).save("AshenTree_Branches.png")
    print("Создано: AshenTree_Branches.png")

    apply_tile_texture(tpl_sapling, wood_bark, leaf_tile, "mixed", trunk_info, top_info).save("AshenSapling.png")
    print("Создано: AshenSapling.png")

if __name__ == "__main__":
    generate_water_textures()
    generate_tree_textures()