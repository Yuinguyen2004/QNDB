from __future__ import annotations

import argparse
import csv
import shutil
import subprocess
from datetime import datetime
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[2]
DEFAULT_INPUT = ROOT / "data" / "training"
DEFAULT_OUTPUT = ROOT / "tools" / "ocr-paddle" / "data" / "prep"

# Normalized boxes for QNDB form page 1 after border trim.
FIELD_BOXES = [
    ("full_name", 1, (0.145, 0.205, 0.765, 0.255)),
    ("birth_day", 1, (0.155, 0.248, 0.285, 0.295)),
    ("birth_month", 1, (0.355, 0.248, 0.465, 0.295)),
    ("birth_year", 1, (0.485, 0.238, 0.660, 0.302)),
    ("phone", 1, (0.665, 0.248, 0.925, 0.295)),
    ("citizen_id", 1, (0.125, 0.288, 0.390, 0.335)),
    ("issue_date", 1, (0.475, 0.288, 0.645, 0.335)),
    ("issue_place", 1, (0.705, 0.288, 0.925, 0.335)),
    ("education", 1, (0.220, 0.565, 0.925, 0.610)),
    ("ethnicity", 1, (0.125, 0.630, 0.335, 0.675)),
    ("religion", 1, (0.430, 0.630, 0.925, 0.675)),
    ("civilian_job", 1, (0.500, 0.675, 0.925, 0.725)),
    ("permanent_address", 1, (0.235, 0.745, 0.925, 0.790)),
    ("current_address", 1, (0.225, 0.790, 0.925, 0.835)),
    ("family_situation", 1, (0.230, 0.835, 0.880, 0.875)),
    ("father_name", 1, (0.185, 0.875, 0.575, 0.920)),
    ("mother_name", 1, (0.185, 0.915, 0.720, 0.960)),
    ("assigned_unit", 1, (0.285, 0.955, 0.925, 0.995)),
]


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Prepare local OCR crop review data from QNDB PDFs.")
    parser.add_argument("--input", type=Path, default=DEFAULT_INPUT)
    parser.add_argument("--out", type=Path, default=DEFAULT_OUTPUT)
    parser.add_argument("--limit", type=int, default=20, help="PDF limit. Use 0 for all.")
    parser.add_argument("--pages", type=int, default=1, help="Pages to render per PDF.")
    parser.add_argument("--dpi", type=int, default=216)
    parser.add_argument("--no-contact-sheet", action="store_true")
    parser.add_argument("--self-test", action="store_true")
    return parser.parse_args()


def pdfs_under(input_dir: Path, limit: int) -> list[Path]:
    pdfs = sorted(input_dir.rglob("*.pdf"))
    return pdfs if limit == 0 else pdfs[:limit]


def render_pdf(pdf_path: Path, out_dir: Path, pages: int, dpi: int) -> list[Path]:
    pdftoppm = shutil.which("pdftoppm")
    if pdftoppm is None:
        raise RuntimeError("missing pdftoppm; install poppler-utils or add Poppler to PATH")

    out_dir.mkdir(parents=True, exist_ok=True)
    prefix = out_dir / "page"
    completed = subprocess.run(
        [
            pdftoppm,
            "-png",
            "-r",
            str(dpi),
            "-f",
            "1",
            "-l",
            str(pages),
            str(pdf_path),
            str(prefix),
        ],
        check=False,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        text=True,
    )
    if completed.returncode != 0:
        raise RuntimeError("pdf render failed")
    return sorted(out_dir.glob("page-*.png"))


def split_two_up(image: Image.Image) -> list[Image.Image]:
    if image.width <= image.height * 1.2:
        return [image]
    half = image.width // 2
    return [
        image.crop((0, 0, half, image.height)),
        image.crop((half, 0, image.width, image.height)),
    ]


def trim_content(image: Image.Image) -> Image.Image:
    gray = image.convert("L")
    mask = gray.point(lambda value: 255 if value < 245 else 0)
    box = mask.getbbox()
    if box is None:
        return image

    x1, y1, x2, y2 = box
    margin = max(12, int(min(image.size) * 0.015))
    x1 = max(0, x1 - margin)
    y1 = max(0, y1 - margin)
    x2 = min(image.width, x2 + margin)
    y2 = min(image.height, y2 + margin)
    if (x2 - x1) < image.width * 0.5 or (y2 - y1) < image.height * 0.5:
        return image
    return image.crop((x1, y1, x2, y2))


def crop_box(image: Image.Image, box: tuple[float, float, float, float]) -> Image.Image:
    x1, y1, x2, y2 = box
    width, height = image.size
    left = max(0, int(width * x1))
    top = max(0, int(height * y1))
    right = min(width, int(width * x2))
    bottom = min(height, int(height * y2))
    if right <= left or bottom <= top:
        raise ValueError("empty crop box")
    return image.crop((left, top, right, bottom))


def make_contact_sheet(records: list[dict[str, str]], run_dir: Path) -> None:
    sample = records[: min(len(records), 80)]
    if not sample:
        return

    columns = 2
    cell_w, cell_h = 560, 150
    sheet = Image.new("RGB", (columns * cell_w, ((len(sample) + 1) // columns) * cell_h), "white")
    draw = ImageDraw.Draw(sheet)

    for index, record in enumerate(sample):
        crop_path = run_dir / record["crop_path"]
        with Image.open(crop_path) as crop:
            thumb = crop.convert("RGB")
            thumb.thumbnail((cell_w - 20, cell_h - 40))
            x = (index % columns) * cell_w + 10
            y = (index // columns) * cell_h + 25
            draw.text((x, y - 18), f'{record["doc_id"]} p{record["page"]} {record["field"]}', fill="black")
            sheet.paste(thumb, (x, y))

    sheet.save(run_dir / "contact_sheet.jpg", quality=85)


def prepare(args: argparse.Namespace) -> tuple[Path, int, int, int]:
    pdfs = pdfs_under(args.input, args.limit)
    run_dir = args.out / datetime.now().strftime("%Y%m%d-%H%M%S")
    pages_dir = run_dir / "pages"
    crops_dir = run_dir / "crops"
    render_dir = run_dir / "_rendered"
    run_dir.mkdir(parents=True, exist_ok=True)
    pages_dir.mkdir(parents=True, exist_ok=True)

    records: list[dict[str, str]] = []
    sources: list[dict[str, str]] = []
    page_units = 0

    for doc_index, pdf_path in enumerate(pdfs, start=1):
        doc_id = f"doc{doc_index:04d}"
        sources.append({"doc_id": doc_id, "source_path": str(pdf_path.relative_to(args.input))})
        rendered_pages = render_pdf(pdf_path, render_dir / doc_id, args.pages, args.dpi)

        for page_index, page_path in enumerate(rendered_pages, start=1):
            with Image.open(page_path) as rendered:
                for side_index, side in enumerate(split_two_up(rendered.convert("RGB")), start=1):
                    page_image = trim_content(side)
                    page_units += 1
                    page_name = f"{doc_id}_p{page_index:02d}_s{side_index}.png"
                    page_image.save(pages_dir / page_name)

                    for field, field_page, box in FIELD_BOXES:
                        if field_page != page_index:
                            continue
                        crop = crop_box(page_image, box)
                        crop_rel = Path("crops") / field / f"{doc_id}_p{page_index:02d}_s{side_index}_{field}.png"
                        crop_path = run_dir / crop_rel
                        crop_path.parent.mkdir(parents=True, exist_ok=True)
                        crop.save(crop_path)
                        records.append(
                            {
                                "doc_id": doc_id,
                                "page": str(page_index),
                                "side": str(side_index),
                                "field": field,
                                "crop_path": crop_rel.as_posix(),
                                "label": "",
                            }
                        )

    with (run_dir / "review_manifest.csv").open("w", encoding="utf-8", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=["doc_id", "page", "side", "field", "crop_path", "label"])
        writer.writeheader()
        writer.writerows(records)

    with (run_dir / "source_index.local.csv").open("w", encoding="utf-8", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=["doc_id", "source_path"])
        writer.writeheader()
        writer.writerows(sources)

    if not args.no_contact_sheet:
        make_contact_sheet(records, run_dir)

    return run_dir, len(pdfs), page_units, len(records)


def self_test() -> None:
    wide = Image.new("RGB", (2000, 1000), "white")
    assert len(split_two_up(wide)) == 2

    page = Image.new("RGB", (1000, 1400), "white")
    draw = ImageDraw.Draw(page)
    draw.rectangle((120, 120, 880, 1280), outline="black", width=3)
    trimmed = trim_content(page)
    assert trimmed.width <= page.width
    assert crop_box(trimmed, FIELD_BOXES[0][2]).size[0] > 0
    print("OK self-test passed.")


def main() -> None:
    args = parse_args()
    if args.self_test:
        self_test()
        return

    run_dir, pdf_count, page_count, crop_count = prepare(args)
    print(f"OK prepared {pdf_count} PDF(s), {page_count} page image(s), {crop_count} crop(s).")
    print(f"Output: {run_dir}")
    print("No source filenames or field values were printed.")


if __name__ == "__main__":
    main()
