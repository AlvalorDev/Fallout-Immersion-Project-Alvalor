#!/usr/bin/env python3
"""Build 128x128 RimWorld apparel textures from generated 2x2 source plates.

The source plate convention is:
  top-left  = south/front worn view
  top-right = north/back worn view
  bottom-left = east/side worn view
  bottom-right = ground/inventory icon

Body apparel is fitted to the five vanilla body-type bounds using the open-source
AdvancedParka reference sprites kept in .scratch during authoring. Headgear is
normalised to a vanilla-friendly 128x128 canvas. The script writes only into the
FIP-MountainRangers texture namespace.
"""

from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
MOD_ROOT = ROOT / "FIP-MountainRangers"
PLATE_ROOT = MOD_ROOT / "SourceAssets" / "TexturePlates"
OUTPUT_ROOT = MOD_ROOT / "Textures" / "FIP_MountainRangers" / "Apparel"
TEMPLATE_ROOT = (
    ROOT
    / ".scratch"
    / "AdvancedParka"
    / "Textures"
    / "Things"
    / "Apparel"
    / "WorkerParka1"
)

BODY_TYPES = ("Male", "Female", "Thin", "Hulk", "Fat")
DIRECTIONS = ("south", "north", "east")
CELL_ORDER = {
    "south": (0, 0),
    "north": (1, 0),
    "east": (0, 1),
    "icon": (1, 1),
}

BODY_ASSETS = {
    "FIP_MR_NorthwestSweater_Navy": "FIP_MR_NorthwestSweater_Navy_plate_v2.png",
    "FIP_MR_NorthwestSweater_Forest": "FIP_MR_NorthwestSweater_Forest_plate_v2.png",
    "FIP_MR_NorthwestSweater_Maroon": "FIP_MR_NorthwestSweater_Maroon_plate_v2.png",
    "FIP_MR_NorthwestVest": "FIP_MR_NorthwestVest_plate.png",
    "FIP_MR_NorthwestSkiPants": "FIP_MR_NorthwestSkiPants_plate.png",
    "FIP_MR_NorthwestSkiJacket_Blue": "FIP_MR_NorthwestSkiJacket_Blue_plate_v3.png",
    "FIP_MR_NorthwestSkiJacket_Red": "FIP_MR_NorthwestSkiJacket_Red_plate_v3.png",
    "FIP_MR_SkiPatrolRangerSet": "FIP_MR_SkiPatrolRangerSet_plate.png",
    "FIP_MR_SkiPatrolMedicSet": "FIP_MR_SkiPatrolMedicSet_plate.png",
    "FIP_MR_OversizedNorthwestJacket": "FIP_MR_OversizedNorthwestJacket_plate.png",
}

HEAD_ASSETS = {
    "FIP_MR_SkiPatrolRangerHat": "FIP_MR_SkiPatrolRangerHat_plate.png",
    "FIP_MR_SkiOMaticHelmet": "FIP_MR_SkiOMaticHelmet_plate.png",
    "FIP_MR_SkiOMaticGogglesDown": "FIP_MR_SkiOMaticGogglesDown_plate.png",
    "FIP_MR_SkiOMaticGogglesUp": "FIP_MR_SkiOMaticGogglesUp_plate.png",
    "FIP_MR_NorthwestBeanie_Black": "FIP_MR_NorthwestBeanie_Black_plate.png",
    "FIP_MR_NorthwestBeanie_Red": "FIP_MR_NorthwestBeanie_Red_plate.png",
    "FIP_MR_NorthwestBeanie_Navy": "FIP_MR_NorthwestBeanie_Navy_plate.png",
}


def alpha_bbox(image: Image.Image, threshold: int = 128) -> tuple[int, int, int, int]:
    alpha = np.asarray(image.getchannel("A"))
    ys, xs = np.where(alpha > threshold)
    if len(xs) == 0:
        raise ValueError("Source cell contains no opaque sprite pixels")
    return int(xs.min()), int(ys.min()), int(xs.max() + 1), int(ys.max() + 1)


def extract_cell(plate: Image.Image, cell: tuple[int, int]) -> Image.Image:
    width, height = plate.size
    half_w, half_h = width // 2, height // 2
    col, row = cell
    region = plate.crop((col * half_w, row * half_h, (col + 1) * half_w, (row + 1) * half_h))
    bbox = alpha_bbox(region)
    pad = max(4, min(region.size) // 100)
    left = max(0, bbox[0] - pad)
    top = max(0, bbox[1] - pad)
    right = min(region.width, bbox[2] + pad)
    bottom = min(region.height, bbox[3] + pad)
    return region.crop((left, top, right, bottom))


def fit_exact(sprite: Image.Image, bbox: tuple[int, int, int, int]) -> Image.Image:
    canvas = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    left, top, right, bottom = bbox
    fitted = sprite.resize((right - left, bottom - top), Image.Resampling.LANCZOS)
    canvas.alpha_composite(fitted, (left, top))
    return canvas


def fit_contained(
    sprite: Image.Image,
    max_size: tuple[int, int],
    center: tuple[int, int] = (64, 64),
) -> Image.Image:
    max_w, max_h = max_size
    scale = min(max_w / sprite.width, max_h / sprite.height)
    size = (max(1, round(sprite.width * scale)), max(1, round(sprite.height * scale)))
    fitted = sprite.resize(size, Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    x = round(center[0] - fitted.width / 2)
    y = round(center[1] - fitted.height / 2)
    canvas.alpha_composite(fitted, (x, y))
    return canvas


def template_bbox(body_type: str, direction: str) -> tuple[int, int, int, int]:
    template = Image.open(TEMPLATE_ROOT / f"Parka_{body_type}_{direction}.png").convert("RGBA")
    return alpha_bbox(template, threshold=1)


def clean_alpha(image: Image.Image) -> Image.Image:
    """Remove only nearly invisible generation haze while retaining antialiasing."""
    rgba = np.asarray(image.convert("RGBA")).copy()
    alpha = rgba[:, :, 3]
    alpha[alpha < 8] = 0
    rgba[:, :, 3] = alpha
    return Image.fromarray(rgba, "RGBA")


def build_body_asset(asset: str, plate_name: str) -> int:
    plate = clean_alpha(Image.open(PLATE_ROOT / plate_name))
    views = {name: extract_cell(plate, cell) for name, cell in CELL_ORDER.items()}
    out_dir = OUTPUT_ROOT / asset
    out_dir.mkdir(parents=True, exist_ok=True)

    count = 0
    for body_type in BODY_TYPES:
        for direction in DIRECTIONS:
            target = fit_exact(views[direction], template_bbox(body_type, direction))
            target.save(out_dir / f"{asset}_{body_type}_{direction}.png", optimize=True)
            count += 1

    icon_template = Image.open(TEMPLATE_ROOT / "Parka.png").convert("RGBA")
    icon = fit_exact(views["icon"], alpha_bbox(icon_template, threshold=1))
    icon.save(out_dir / f"{asset}.png", optimize=True)
    return count + 1


def build_head_asset(asset: str, plate_name: str) -> int:
    plate = clean_alpha(Image.open(PLATE_ROOT / plate_name))
    views = {name: extract_cell(plate, cell) for name, cell in CELL_ORDER.items()}
    out_dir = OUTPUT_ROOT / asset
    out_dir.mkdir(parents=True, exist_ok=True)

    # A broad 116x88 headwear envelope matches vanilla 128x128 head overlays.
    for direction in DIRECTIONS:
        worn = fit_contained(views[direction], (116, 88), center=(64, 61))
        worn.save(out_dir / f"{asset}_{direction}.png", optimize=True)
    icon = fit_contained(views["icon"], (116, 116), center=(64, 64))
    icon.save(out_dir / f"{asset}.png", optimize=True)
    return 4


def validate_outputs() -> None:
    expected: list[Path] = []
    for asset in BODY_ASSETS:
        out_dir = OUTPUT_ROOT / asset
        expected.append(out_dir / f"{asset}.png")
        expected.extend(
            out_dir / f"{asset}_{body_type}_{direction}.png"
            for body_type in BODY_TYPES
            for direction in DIRECTIONS
        )
    for asset in HEAD_ASSETS:
        out_dir = OUTPUT_ROOT / asset
        expected.append(out_dir / f"{asset}.png")
        expected.extend(out_dir / f"{asset}_{direction}.png" for direction in DIRECTIONS)

    missing = [path for path in expected if not path.is_file()]
    if missing:
        raise FileNotFoundError("Missing output textures:\n" + "\n".join(map(str, missing)))

    invalid: list[str] = []
    for path in expected:
        with Image.open(path) as image:
            if image.size != (128, 128) or image.mode != "RGBA":
                invalid.append(f"{path}: {image.size} {image.mode}")
    if invalid:
        raise ValueError("Invalid output textures:\n" + "\n".join(invalid))


def main() -> None:
    missing = [
        PLATE_ROOT / plate
        for plate in (*BODY_ASSETS.values(), *HEAD_ASSETS.values())
        if not (PLATE_ROOT / plate).is_file()
    ]
    if missing:
        raise FileNotFoundError("Missing source plates:\n" + "\n".join(map(str, missing)))
    if not TEMPLATE_ROOT.is_dir():
        raise FileNotFoundError(f"Missing authoring templates: {TEMPLATE_ROOT}")

    total = 0
    for asset, plate in BODY_ASSETS.items():
        total += build_body_asset(asset, plate)
    for asset, plate in HEAD_ASSETS.items():
        total += build_head_asset(asset, plate)
    validate_outputs()
    print(f"Built {total} PNG textures for {len(BODY_ASSETS) + len(HEAD_ASSETS)} apparel variants.")


if __name__ == "__main__":
    main()
