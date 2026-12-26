import glob
import os
from PIL import Image

TARGET_W = 1600
TARGET_H = 900
BLEND_W = 180


def find_source_image():
    for ext in ("*.jpg", "*.jpeg", "*.png", "*.webp"):
        for path in glob.glob(ext):
            name = os.path.basename(path)
            if not name.startswith("AshenBg_"):
                return path
    return None


def smoothstep(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)


def make_seamless_full(src_path):
    img = Image.open(src_path).convert("RGBA")
    resized = img.resize((TARGET_W + BLEND_W, TARGET_H), Image.Resampling.LANCZOS)
    result = resized.crop((0, 0, TARGET_W, TARGET_H)).copy()

    left_strip = resized.crop((0, 0, BLEND_W, TARGET_H))
    right_strip = resized.crop((TARGET_W, 0, TARGET_W + BLEND_W, TARGET_H))

    mask = Image.new("L", (BLEND_W, 1))
    for x in range(BLEND_W):
        s = smoothstep(x / max(1, BLEND_W - 1))
        mask.putpixel((x, 0), int(s * 255))
    mask = mask.resize((BLEND_W, TARGET_H), Image.Resampling.BILINEAR)

    blended = Image.composite(left_strip, right_strip, mask)
    result.paste(blended, (0, 0))
    result.save("AshenBg_Full.png")
    print("Готово! Создан бесшовный файл AshenBg_Full.png (1600x900)")


if __name__ == "__main__":
    src = find_source_image()
    if not src:
        print("Положи исходную картинку фона в папку gegwdwdw\\Backgrounds\\ и запусти скрипт снова.")
    else:
        print(f"Обработка: {src}")
        make_seamless_full(src)