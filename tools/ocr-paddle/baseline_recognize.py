from __future__ import annotations

import argparse
import csv
import os
import re
import statistics
import time
from collections import defaultdict
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[2]
PREP_ROOT = ROOT / "tools" / "ocr-paddle" / "data" / "prep"
MODEL_NAME = os.environ.get("OCR_PADDLE_MODEL", "latin_PP-OCRv5_mobile_rec")
INPUT_WIDTH = int(os.environ.get("OCR_PADDLE_INPUT_WIDTH", "960"))
NUMERIC_FIELD_CONFIGS = {
    "birth_day": ("latin_PP-OCRv5_mobile_rec", 640),
    "birth_month": ("PP-OCRv5_mobile_rec", 320),
    "birth_year": ("latin_PP-OCRv3_mobile_rec", 960),
    "citizen_id": ("en_PP-OCRv5_mobile_rec", 320),
}

os.environ.setdefault("PADDLE_PDX_CACHE_HOME", str(ROOT / "tools" / "ocr-paddle" / "models"))
os.environ.setdefault("PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK", "True")

from paddleocr import TextRecognition  # noqa: E402


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Run local PaddleOCR recognition over a crop manifest.")
    parser.add_argument("--run", type=Path, default=None, help="Prepared crop run directory. Defaults to latest.")
    parser.add_argument("--limit", type=int, default=0, help="Crop limit. Use 0 for all.")
    parser.add_argument("--numeric-tuned", action="store_true", help="Use field-specific mobile OCR settings for numeric crops.")
    parser.add_argument("--self-test", action="store_true")
    return parser.parse_args()


def latest_run() -> Path:
    runs = sorted(path for path in PREP_ROOT.glob("*") if path.is_dir())
    if not runs:
        raise RuntimeError("no prepared crop runs found")
    return runs[-1]


def load_manifest(run_dir: Path, limit: int) -> list[dict[str, str]]:
    manifest = run_dir / "review_manifest.csv"
    with manifest.open(encoding="utf-8", newline="") as handle:
        rows = list(csv.DictReader(handle))
    return rows if limit == 0 else rows[:limit]


def unpack_prediction(item: object) -> tuple[str, float]:
    payload = item.json if hasattr(item, "json") else item
    if not isinstance(payload, dict):
        return "", 0.0
    res = payload.get("res")
    if not isinstance(res, dict):
        return "", 0.0
    return str(res.get("rec_text") or ""), float(res.get("rec_score") or 0.0)


def recognition_config(field: str, numeric_tuned: bool) -> tuple[str, int]:
    if numeric_tuned and field in NUMERIC_FIELD_CONFIGS:
        return NUMERIC_FIELD_CONFIGS[field]
    return MODEL_NAME, INPUT_WIDTH


def recognize(run_dir: Path, limit: int, numeric_tuned: bool = False) -> tuple[Path, Path, int]:
    rows = load_manifest(run_dir, limit)
    profile = "numeric_tuned" if numeric_tuned else "baseline"
    output_path = run_dir / f"paddle_{profile}_predictions.local.csv"
    summary_path = run_dir / f"paddle_{profile}_summary.csv"

    recognizers: dict[tuple[str, int], TextRecognition] = {}
    predictions: list[dict[str, str]] = []

    try:
        for row in rows:
            crop_path = run_dir / row["crop_path"]
            model_name, input_width = recognition_config(row["field"], numeric_tuned)
            key = (model_name, input_width)
            recognizer = recognizers.get(key)
            if recognizer is None:
                recognizer = TextRecognition(model_name=model_name, input_shape=(3, 48, input_width))
                recognizers[key] = recognizer
            try:
                result = list(recognizer.predict(str(crop_path)))
                text, score = unpack_prediction(result[0]) if result else ("", 0.0)
                error = ""
            except Exception as exc:  # noqa: BLE001 - per-crop failure should not kill the batch.
                text, score, error = "", 0.0, type(exc).__name__

            predictions.append(
                {
                    "doc_id": row["doc_id"],
                    "page": row["page"],
                    "side": row["side"],
                    "field": row["field"],
                    "crop_path": row["crop_path"],
                    "model_name": model_name,
                    "input_width": str(input_width),
                    "pred_text": text,
                    "rec_score": f"{score:.6f}",
                    "pred_len": str(len(text.strip())),
                    "error": error,
                }
            )
    finally:
        for recognizer in recognizers.values():
            recognizer.close()

    with output_path.open("w", encoding="utf-8", newline="") as handle:
        writer = csv.DictWriter(
            handle,
            fieldnames=[
                "doc_id",
                "page",
                "side",
                "field",
                "crop_path",
                "model_name",
                "input_width",
                "pred_text",
                "rec_score",
                "pred_len",
                "error",
            ],
        )
        writer.writeheader()
        writer.writerows(predictions)

    summary_rows = summarize(predictions)
    with summary_path.open("w", encoding="utf-8", newline="") as handle:
        writer = csv.DictWriter(
            handle,
            fieldnames=[
                "field",
                "count",
                "nonempty",
                "empty",
                "errors",
                "avg_score",
                "avg_pred_len",
                "digit_rows",
                "letter_rows",
                "avg_digits",
                "valid_numeric_shape",
            ],
        )
        writer.writeheader()
        writer.writerows(summary_rows)

    return output_path, summary_path, len(predictions)


def summarize(predictions: list[dict[str, str]]) -> list[dict[str, str]]:
    groups: dict[str, list[dict[str, str]]] = defaultdict(list)
    for row in predictions:
        groups[row["field"]].append(row)

    summary = []
    for field in sorted(groups):
        rows = groups[field]
        scores = [float(row["rec_score"]) for row in rows if not row["error"]]
        lengths = [int(row["pred_len"]) for row in rows if not row["error"]]
        digit_counts = [len(re.findall(r"\d", row["pred_text"])) for row in rows if not row["error"]]
        nonempty = sum(1 for row in rows if row["pred_len"] != "0" and not row["error"])
        errors = sum(1 for row in rows if row["error"])
        summary.append(
            {
                "field": field,
                "count": str(len(rows)),
                "nonempty": str(nonempty),
                "empty": str(len(rows) - nonempty - errors),
                "errors": str(errors),
                "avg_score": f"{statistics.fmean(scores):.4f}" if scores else "0.0000",
                "avg_pred_len": f"{statistics.fmean(lengths):.1f}" if lengths else "0.0",
                "digit_rows": str(sum(1 for count in digit_counts if count)),
                "letter_rows": str(sum(1 for row in rows if not row["error"] and re.search(r"[A-Za-zÀ-ỹ]", row["pred_text"]))),
                "avg_digits": f"{statistics.fmean(digit_counts):.1f}" if digit_counts else "0.0",
                "valid_numeric_shape": str(sum(1 for row in rows if has_valid_numeric_shape(field, row["pred_text"]))),
            }
        )
    return summary


def has_valid_numeric_shape(field: str, text: str) -> bool:
    digits = "".join(re.findall(r"\d", text))
    if field in {"birth_day", "birth_month"}:
        return 1 <= len(digits) <= 2
    if field == "birth_year":
        return len(digits) == 4
    if field == "citizen_id":
        return len(digits) == 12
    if field == "phone":
        return 9 <= len(digits) <= 11
    if field == "issue_date":
        return len(digits) in {6, 8}
    return False


def print_summary(summary_path: Path) -> None:
    with summary_path.open(encoding="utf-8", newline="") as handle:
        rows = list(csv.DictReader(handle))
    print("field,count,nonempty,empty,errors,avg_score,avg_pred_len,digit_rows,letter_rows,avg_digits,valid_numeric_shape")
    for row in rows:
        print(
            f"{row['field']},{row['count']},{row['nonempty']},{row['empty']},"
            f"{row['errors']},{row['avg_score']},{row['avg_pred_len']},"
            f"{row['digit_rows']},{row['letter_rows']},{row['avg_digits']},{row['valid_numeric_shape']}"
        )


def self_test() -> None:
    run_dir = ROOT / "tools" / "ocr-paddle" / "runs" / "baseline-self-test"
    crop_dir = run_dir / "crops" / "probe"
    crop_dir.mkdir(parents=True, exist_ok=True)
    image_path = crop_dir / "probe.png"

    image = Image.new("RGB", (700, 120), "white")
    draw = ImageDraw.Draw(image)
    font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 42)
    draw.text((20, 34), "Probe 012345", fill="black", font=font)
    image.save(image_path)

    with (run_dir / "review_manifest.csv").open("w", encoding="utf-8", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=["doc_id", "page", "side", "field", "crop_path", "label"])
        writer.writeheader()
        writer.writerow(
            {
                "doc_id": "doc0000",
                "page": "1",
                "side": "1",
                "field": "probe",
                "crop_path": "crops/probe/probe.png",
                "label": "",
            }
        )

    _, summary_path, count = recognize(run_dir, 0)
    assert count == 1
    with (run_dir / "paddle_baseline_predictions.local.csv").open(encoding="utf-8", newline="") as handle:
        prediction = next(csv.DictReader(handle))
    assert "Probe" in prediction["pred_text"], prediction
    assert "012345" in prediction["pred_text"].replace(" ", ""), prediction
    print_summary(summary_path)
    print("OK self-test passed.")


def main() -> None:
    args = parse_args()
    started = time.perf_counter()

    if args.self_test:
        self_test()
        return

    run_dir = args.run or latest_run()
    output_path, summary_path, count = recognize(run_dir, args.limit, numeric_tuned=args.numeric_tuned)
    elapsed = time.perf_counter() - started
    print_summary(summary_path)
    print(f"OK recognized {count} crop(s) in {elapsed:.1f}s.")
    print(f"Profile: {'numeric-tuned' if args.numeric_tuned else 'baseline'}")
    print(f"Predictions: {output_path}")
    print("Prediction text is local-only; do not commit or paste it.")


if __name__ == "__main__":
    main()
