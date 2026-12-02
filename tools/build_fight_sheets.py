"""Build Chaos Front battle animation sprite sheets for Gundam mod units.

Each sheet is a horizontal strip of 8 fixed-size cells matching the vanilla
AnimatorController cell geometry (pivot=(0.5, 0.5), ppu=100, facing LEFT):
  Col 0: float   (idle/ready)
  Col 1: move    (forward flight/dash)
  Col 2: weapon1_a (aim/charge)
  Col 3: weapon1_b (fire/recoil)
  Col 4: dodge   (evade/bank)
  Col 5: hurt    (flinch)
  Col 6: shield  (guard)
  Col 7: dead    (damaged)
"""
from __future__ import annotations

from pathlib import Path
from PIL import Image, ImageEnhance

ROOT = Path(__file__).resolve().parents[1]
PROC = ROOT / "raw" / "genesis_processed"
CONTENT = ROOT / "plugins" / "CfGundamMod" / "content"


def trim_alpha(im: Image.Image, pad: int = 1) -> Image.Image:
    im = im.convert("RGBA")
    bbox = im.getbbox()
    if not bbox:
        return im
    l, t, r, b = bbox
    return im.crop(
        (max(0, l - pad), max(0, t - pad), min(im.width, r + pad), min(im.height, b + pad))
    )


def place_in_cell(
    src: Image.Image,
    cell_w: int,
    cell_h: int,
    max_w: int,
    max_h: int,
    dx_off: int = 0,
    dy_off: int = 0,
    angle: float = 0.0,
    darken: float = 1.0,
) -> Image.Image:
    art = trim_alpha(src)
    scale = min(max_w / art.width, max_h / art.height)
    nw = max(1, int(round(art.width * scale)))
    nh = max(1, int(round(art.height * scale)))
    resized = art.resize((nw, nh), Image.Resampling.LANCZOS)
    if angle != 0.0:
        resized = resized.rotate(angle, resample=Image.Resampling.BICUBIC, expand=True)
    if darken < 1.0:
        r, g, b, a = resized.split()
        rgb = Image.merge("RGB", (r, g, b))
        rgb = ImageEnhance.Brightness(rgb).enhance(darken)
        resized = Image.merge("RGBA", (*rgb.split(), a))
    canvas = Image.new("RGBA", (cell_w, cell_h), (0, 0, 0, 0))
    dx = (cell_w - resized.width) // 2 + dx_off
    dy = (cell_h - resized.height) // 2 + dy_off
    canvas.alpha_composite(resized, (dx, dy))
    return canvas


def build_grid(cells: list[Image.Image], cell_w: int, cell_h: int, cols: int = 4) -> Image.Image:
    rows = (len(cells) + cols - 1) // cols
    sheet = Image.new("RGBA", (cell_w * cols, cell_h * rows), (0, 0, 0, 0))
    for i, cell in enumerate(cells):
        c = i % cols
        r = i // cols
        sheet.paste(cell, (c * cell_w, r * cell_h), cell)
    return sheet


def load(name: str) -> Image.Image:
    return Image.open(PROC / name).convert("RGBA")


def main() -> None:
    CONTENT.mkdir(parents=True, exist_ok=True)

    # 1. RX-78-2 (template 82: 256x256 cells, unit82 ~88x84 centered near (123, 133))
    rx_ready = load("rx78_map_fr2.png")
    rx_dash = load("rx78_map_fr6.png")
    rx_evade = load("rx78_map_fr5.png")
    rx_guard = load("rx78_map_fr8.png")
    rx_cells = [
        place_in_cell(rx_ready, 256, 256, 94, 90, dx_off=-4, dy_off=4),                   # 0 float
        place_in_cell(rx_dash,  256, 256, 96, 90, dx_off=-8, dy_off=2, angle=4),          # 1 move
        place_in_cell(rx_dash,  256, 256, 98, 92, dx_off=-14, dy_off=2, angle=2),         # 2 weapon1_a (aim)
        place_in_cell(rx_ready, 256, 256, 96, 90, dx_off=2, dy_off=0, angle=-4),          # 3 weapon1_b (recoil)
        place_in_cell(rx_evade, 256, 256, 94, 90, dx_off=6, dy_off=-6, angle=-6),         # 4 dodge
        place_in_cell(rx_guard, 256, 256, 92, 88, dx_off=6, dy_off=6, angle=-8),          # 5 hurt
        place_in_cell(rx_guard, 256, 256, 94, 90, dx_off=-10, dy_off=4),                  # 6 shield
        place_in_cell(rx_guard, 256, 256, 90, 86, dx_off=6, dy_off=8, angle=-12, darken=0.72),  # 7 dead
    ]
    rx_strip = build_grid(rx_cells, 256, 256)
    rx_strip.save(CONTENT / "fight-rx78.png")
    print(f"wrote fight-rx78.png {rx_strip.size}")

    # 2. Zaku II (template 49: 256x256 cells, unit49 ~79x76 centered near (125, 139))
    zk_ready = load("zaku_map_fr2.png")
    zk_dash = load("zaku_map_fr6.png")
    zk_shield = load("zaku_map_fr5.png")
    zk_front = load("zaku_map_fr1.png")
    zk_cells = [
        place_in_cell(zk_ready,  256, 256, 86, 84, dx_off=-2, dy_off=8),                  # 0 float
        place_in_cell(zk_dash,   256, 256, 88, 86, dx_off=-8, dy_off=6, angle=4),         # 1 move
        place_in_cell(zk_ready,  256, 256, 88, 86, dx_off=-12, dy_off=8),                 # 2 weapon1_a (fire A)
        place_in_cell(zk_ready,  256, 256, 88, 86, dx_off=-6, dy_off=6, angle=-3),        # 3 weapon1_b (recoil B)
        place_in_cell(zk_dash,   256, 256, 86, 84, dx_off=6, dy_off=-6, angle=-6),        # 4 dodge
        place_in_cell(zk_front,  256, 256, 84, 82, dx_off=6, dy_off=8, angle=-8),         # 5 hurt
        place_in_cell(zk_shield, 256, 256, 86, 84, dx_off=-8, dy_off=8),                  # 6 shield
        place_in_cell(zk_front,  256, 256, 82, 80, dx_off=6, dy_off=10, angle=-12, darken=0.72),  # 7 dead
    ]
    zk_strip = build_grid(zk_cells, 256, 256)
    zk_strip.save(CONTENT / "fight-zaku2.png")
    print(f"wrote fight-zaku2.png {zk_strip.size}")

    # 3. Elmeth (template 60: 360x360 cells, unit60 ~287x130 centered near (178, 188))
    el_left = load("elmeth_q2.png")
    el_cells = [
        place_in_cell(el_left, 360, 360, 240, 210, dx_off=0, dy_off=4),                   # 0 float
        place_in_cell(el_left, 360, 360, 240, 210, dx_off=-10, dy_off=4, angle=4),        # 1 move
        place_in_cell(el_left, 360, 360, 244, 214, dx_off=-6, dy_off=0, angle=-3),        # 2 weapon1_a
        place_in_cell(el_left, 360, 360, 244, 214, dx_off=6, dy_off=4, angle=-5),         # 3 weapon1_b
        place_in_cell(el_left, 360, 360, 236, 206, dx_off=10, dy_off=-12, angle=8),       # 4 dodge
        place_in_cell(el_left, 360, 360, 236, 206, dx_off=10, dy_off=8, angle=-10),       # 5 hurt
        place_in_cell(el_left, 360, 360, 240, 210, dx_off=-6, dy_off=4),                  # 6 shield
        place_in_cell(el_left, 360, 360, 232, 202, dx_off=12, dy_off=12, angle=-14, darken=0.72),  # 7 dead
    ]
    el_strip = build_grid(el_cells, 360, 360)
    el_strip.save(CONTENT / "fight-elmeth.png")
    print(f"wrote fight-elmeth.png {el_strip.size}")

    # 4. White Base (template 12: 640x320 cells, unit12 ~577x202 centered near (333, 162))
    wb_left = load("wb_map_fr2.png")
    wb_cells = [
        place_in_cell(wb_left, 640, 320, 480, 250, dx_off=10, dy_off=2),                  # 0 float
        place_in_cell(wb_left, 640, 320, 480, 250, dx_off=-4, dy_off=2, angle=2),         # 1 move
        place_in_cell(wb_left, 640, 320, 480, 250, dx_off=4, dy_off=2),                   # 2 weapon1_a
        place_in_cell(wb_left, 640, 320, 480, 250, dx_off=16, dy_off=2, angle=-2),        # 3 weapon1_b (recoil)
        place_in_cell(wb_left, 640, 320, 470, 245, dx_off=14, dy_off=-12, angle=4),       # 4 dodge
        place_in_cell(wb_left, 640, 320, 475, 245, dx_off=14, dy_off=8, angle=-5),        # 5 hurt
        place_in_cell(wb_left, 640, 320, 480, 250, dx_off=10, dy_off=2),                  # 6 shield
        place_in_cell(wb_left, 640, 320, 470, 245, dx_off=16, dy_off=12, angle=-8, darken=0.72),  # 7 dead
    ]
    wb_strip = build_grid(wb_cells, 640, 320)
    wb_strip.save(CONTENT / "fight-whitebase.png")
    print(f"wrote fight-whitebase.png {wb_strip.size}")


if __name__ == "__main__":
    main()
