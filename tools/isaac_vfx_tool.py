"""Reusable helper CLI for extracting local Binding of Isaac: Repentance assets
into BindingOfTheSpire's assets/embedded/ folder (strictly read-only against the game dir).

Usage examples:
  python tools/isaac_vfx_tool.py list-embedded [--filter bomb]
  python tools/isaac_vfx_tool.py inspect-anm2 <sandbox_resources_dir> <rel_anm2_path>
  python tools/isaac_vfx_tool.py extract-wav <sandbox_resources_dir> <rel_wav_path> <target_filename.wav>
  python tools/isaac_vfx_tool.py extract-anm2 <sandbox_resources_dir> <rel_anm2_path> <target_filename.png>
  python tools/isaac_vfx_tool.py search <sandbox_resources_dir> <keyword>
"""

from __future__ import annotations

import argparse
import hashlib
import pathlib
import re
import shutil
import sys
import xml.etree.ElementTree as ET

PROJECT_DIR = pathlib.Path(__file__).resolve().parent.parent
EMBEDDED_DIR = PROJECT_DIR / "assets" / "embedded"
ISAAC_GAME_DIR = pathlib.Path(r"E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth")
RESOURCE_EXTRACTOR = ISAAC_GAME_DIR / "tools" / "ResourceExtractor" / "ResourceExtractor.exe"


def sha256_file(path: pathlib.Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def const_name_from_filename(filename: str) -> str:
    stem = pathlib.Path(filename).stem
    return re.sub(r"[^A-Za-z0-9]+", "_", stem).upper().strip("_")


def resolve_ci(base: pathlib.Path, rel: str) -> pathlib.Path | None:
    target = rel.replace("\\", "/").lstrip("/")
    exact = base / target
    if exact.exists():
        return exact
    lower = target.lower()
    for p in base.rglob("*"):
        if p.is_file() and p.relative_to(base).as_posix().lower() == lower:
            return p
    return None


def cmd_info(_: argparse.Namespace) -> None:
    print(f"PROJECT_DIR       : {PROJECT_DIR}")
    print(f"EMBEDDED_DIR      : {EMBEDDED_DIR} (exists={EMBEDDED_DIR.exists()})")
    print(f"ISAAC_GAME_DIR    : {ISAAC_GAME_DIR} (exists={ISAAC_GAME_DIR.exists()})")
    print(f"RESOURCE_EXTRACTOR: {RESOURCE_EXTRACTOR} (exists={RESOURCE_EXTRACTOR.exists()})")
    print("\nNote: Never modify ISAAC_GAME_DIR. Copy .a archives to a temp sandbox and run")
    print("ResourceExtractor.exe there to produce <sandbox_resources_dir>.")


def cmd_list_embedded(args: argparse.Namespace) -> None:
    if not EMBEDDED_DIR.exists():
        print("assets/embedded/ not found", file=sys.stderr)
        sys.exit(1)
    needle = (args.filter or "").lower()
    files = sorted(p for p in EMBEDDED_DIR.iterdir() if p.is_file() and (not needle or needle in p.name.lower()))
    for p in files:
        print(f"{p.name:48s} {p.stat().st_size:8d} bytes")
    print(f"\nTotal: {len(files)} file(s)")


def cmd_search(args: argparse.Namespace) -> None:
    base = pathlib.Path(args.resources_dir)
    needle = args.keyword.lower()
    exts = {".wav", ".anm2", ".png", ".xml"}
    hits = []
    for p in base.rglob("*"):
        if p.is_file() and p.suffix.lower() in exts:
            rel = p.relative_to(base).as_posix()
            if needle in rel.lower():
                hits.append(rel)
    hits.sort()
    for h in hits[: args.limit]:
        print(h)
    print(f"\nMatched {len(hits)} file(s) (showing {min(len(hits), args.limit)})")


def cmd_extract_wav(args: argparse.Namespace) -> None:
    base = pathlib.Path(args.resources_dir)
    src = resolve_ci(base, args.rel_path)
    if src is None:
        print(f"Not found under {base}: {args.rel_path}", file=sys.stderr)
        sys.exit(1)
    dest_name = args.target_name if args.target_name.lower().endswith(".wav") else f"{args.target_name}.wav"
    dest = EMBEDDED_DIR / dest_name
    EMBEDDED_DIR.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, dest)
    digest = sha256_file(dest)
    const = const_name_from_filename(dest_name)
    print(f"Copied : {src} -> {dest}")
    print(f"Size   : {dest.stat().st_size} bytes")
    print(f"SHA-256: {digest}")
    print(f"\nSoundKeys.cs snippet:\n\tconst string {const} = \"{dest_name}\";")


def parse_anm2_summary(anm2_path: pathlib.Path) -> tuple[int, list[str], list[tuple[int, int, int, int, int]]]:
    tree = ET.parse(anm2_path)
    root = tree.getroot()
    info = root.find("Info")
    fps = int(info.attrib.get("Fps", "30")) if info is not None else 30
    sheets = [s.attrib.get("Path", "") for s in root.findall("./Content/Spritesheets/Spritesheet")]
    frames: list[tuple[int, int, int, int, int]] = []
    first_anim = root.find("./Animations/Animation")
    if first_anim is not None:
        for f in first_anim.findall("./LayerAnimations/LayerAnimation/Frame"):
            if f.attrib.get("Visible", "true").lower() == "false":
                continue
            xc = int(float(f.attrib.get("XCrop", "0")))
            yc = int(float(f.attrib.get("YCrop", "0")))
            w = int(float(f.attrib.get("Width", "0")))
            h = int(float(f.attrib.get("Height", "0")))
            d = int(float(f.attrib.get("Delay", "1")))
            if w > 0 and h > 0:
                frames.append((xc, yc, w, h, d))
    return fps, sheets, frames


def cmd_inspect_anm2(args: argparse.Namespace) -> None:
    base = pathlib.Path(args.resources_dir)
    src = resolve_ci(base, args.rel_path)
    if src is None:
        print(f"Not found under {base}: {args.rel_path}", file=sys.stderr)
        sys.exit(1)
    fps, sheets, frames = parse_anm2_summary(src)
    print(f"ANM2  : {src}")
    print(f"FPS   : {fps}")
    print(f"Sheets: {sheets}")
    print(f"Frames ({len(frames)}):")
    for i, (x, y, w, h, d) in enumerate(frames[:32]):
        print(f"  [{i:02d}] new Rect2({x}, {y}, {w}, {h}) // delay={d}")
    if len(frames) > 32:
        print(f"  ... ({len(frames) - 32} more frames omitted)")


def cmd_extract_anm2(args: argparse.Namespace) -> None:
    base = pathlib.Path(args.resources_dir)
    anm2 = resolve_ci(base, args.rel_path)
    if anm2 is None:
        print(f"ANM2 not found under {base}: {args.rel_path}", file=sys.stderr)
        sys.exit(1)
    fps, sheets, frames = parse_anm2_summary(anm2)
    if not sheets:
        print(f"No spritesheets listed in {anm2}", file=sys.stderr)
        sys.exit(1)
    sheet_rel = sheets[args.sheet_index]
    # ANM2 spritesheet paths are relative to the anm2 file's directory
    sheet_src = (anm2.parent / sheet_rel).resolve()
    if not sheet_src.exists():
        sheet_src = resolve_ci(base, f"gfx/{sheet_rel}") or sheet_src
    if not sheet_src.exists():
        print(f"Spritesheet not found: {sheet_src}", file=sys.stderr)
        sys.exit(1)
    dest_name = args.target_name if args.target_name.lower().endswith(".png") else f"{args.target_name}.png"
    dest = EMBEDDED_DIR / dest_name
    EMBEDDED_DIR.mkdir(parents=True, exist_ok=True)
    shutil.copy2(sheet_src, dest)
    const = const_name_from_filename(dest_name)
    print(f"Copied : {sheet_src} -> {dest}")
    print(f"Size   : {dest.stat().st_size} bytes")
    print(f"SHA-256: {sha256_file(dest)}")
    print(f"FPS    : {fps}")
    print(f"\nSoundKeys.cs snippet:\n\tconst string {const} = \"{dest_name}\";")
    print("\nC# Rect2 frames:")
    for x, y, w, h, d in frames[:24]:
        print(f"\tnew Rect2({x}, {y}, {w}, {h}), // delay={d}")


def main() -> None:
    parser = argparse.ArgumentParser(description="Local Isaac VFX/SFX helper for BindingOfTheSpire")
    sub = parser.add_subparsers(dest="cmd", required=True)

    sub.add_parser("info", help="Show local Isaac paths and sandbox status").set_defaults(func=cmd_info)

    p_list = sub.add_parser("list-embedded", help="List already embedded assets in assets/embedded/")
    p_list.add_argument("--filter", default="", help="Optional substring filter")
    p_list.set_defaults(func=cmd_list_embedded)

    p_search = sub.add_parser("search", help="Search unpacked Isaac resources dir")
    p_search.add_argument("resources_dir")
    p_search.add_argument("keyword")
    p_search.add_argument("--limit", type=int, default=40)
    p_search.set_defaults(func=cmd_search)

    p_wav = sub.add_parser("extract-wav", help="Copy a lossless WAV into assets/embedded/")
    p_wav.add_argument("resources_dir")
    p_wav.add_argument("rel_path")
    p_wav.add_argument("target_name")
    p_wav.set_defaults(func=cmd_extract_wav)

    p_insp = sub.add_parser("inspect-anm2", help="Inspect FPS, spritesheets, and Rect2 frames of an .anm2")
    p_insp.add_argument("resources_dir")
    p_insp.add_argument("rel_path")
    p_insp.set_defaults(func=cmd_inspect_anm2)

    p_anm = sub.add_parser("extract-anm2", help="Copy ANM2 spritesheet PNG into assets/embedded/ and print Rect2s")
    p_anm.add_argument("resources_dir")
    p_anm.add_argument("rel_path")
    p_anm.add_argument("target_name")
    p_anm.add_argument("--sheet-index", type=int, default=0)
    p_anm.set_defaults(func=cmd_extract_anm2)

    args = parser.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
