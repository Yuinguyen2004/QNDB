from __future__ import annotations

import argparse
import csv
import os
import re
import statistics
import tempfile
import time
from collections import defaultdict
from contextlib import redirect_stderr, redirect_stdout
from io import StringIO
from pathlib import Path
from typing import Any

from PIL import Image, ImageDraw, ImageFont

from workspace_preflight import ensure_encrypted_workspace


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
BIRTHLINE_BOX = (0.1445, 0.2347, 0.6499, 0.2998)
BIRTHLINE_TIGHT_BOX = (0.1546, 0.2379, 0.6347, 0.2918)
CCCD_FALLBACK_BOX = (0.145, 0.288, 0.410, 0.335)
DATE_LINE_MODEL = "latin_PP-OCRv5_mobile_rec"
DATE_LINE_ATTEMPTS = {
    "birth_day": [
        ("birthline_tight_1280", BIRTHLINE_TIGHT_BOX, 1280),
        ("birthline_1280", BIRTHLINE_BOX, 1280),
    ],
    "birth_month": [
        ("birthline_tight_1280", BIRTHLINE_TIGHT_BOX, 1280),
        ("birthline_1280", BIRTHLINE_BOX, 1280),
    ],
    "birth_year": [
        ("birthline_tight_1280", BIRTHLINE_TIGHT_BOX, 1280),
        ("birthline_960", BIRTHLINE_BOX, 960),
    ],
}
ROW_KEY_FIELDS = ("doc_id", "page", "side", "field", "crop_path")
CCCD_LABEL_PATTERN = re.compile(r"[0-9]{12}")

os.environ.setdefault("PADDLE_PDX_CACHE_HOME", str(ROOT / "tools" / "ocr-paddle" / "models"))
os.environ.setdefault("PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK", "True")

def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Run local PaddleOCR recognition over a crop manifest.")
    parser.add_argument("--run", type=Path, default=None, help="Prepared crop run directory. Defaults to latest.")
    parser.add_argument("--limit", type=int, default=0, help="Crop limit. Use 0 for all.")
    parser.add_argument("--numeric-tuned", action="store_true", help="Use field-specific mobile OCR settings for numeric crops.")
    parser.add_argument("--numeric-ensemble", action="store_true", help="Try date-line OCR fallbacks and numeric extraction.")
    parser.add_argument("--self-test", action="store_true")
    return parser.parse_args()


def latest_run() -> Path:
    runs = sorted(path for path in PREP_ROOT.glob("*") if path.is_dir())
    if not runs:
        raise RuntimeError("no prepared crop runs found")
    return runs[-1]


def load_manifest(run_dir: Path, limit: int) -> list[dict[str, str]]:
    manifest = resolve_within(run_dir, "review_manifest.csv")
    with manifest.open(encoding="utf-8", newline="") as handle:
        rows = list(csv.DictReader(handle))
    return rows if limit == 0 else rows[:limit]


def resolve_within(root: Path, relative_path: str | Path) -> Path:
    allowed_root = root.resolve()
    relative = Path(relative_path)
    if relative.is_absolute() or ".." in relative.parts:
        raise ValueError("path escapes allowed root")
    path = root
    for part in relative.parts:
        path /= part
        if path.is_symlink():
            raise ValueError("path escapes allowed root")
    resolved_path = path.resolve()
    if not resolved_path.is_relative_to(allowed_root):
        raise ValueError("path escapes allowed root")
    return resolved_path


def stage_csv(path: Path, fields: list[str], rows: list[dict[str, str]]) -> Path:
    fd, temporary = tempfile.mkstemp(prefix=".ocr-", dir=path.parent)
    try:
        with os.fdopen(fd, "w", encoding="utf-8", newline="") as handle:
            writer = csv.DictWriter(handle, fieldnames=fields)
            writer.writeheader()
            writer.writerows(rows)
            handle.flush()
            os.fsync(handle.fileno())
        os.chmod(temporary, 0o600)
    except Exception:
        Path(temporary).unlink(missing_ok=True)
        raise
    return Path(temporary)


def publish_csvs(items: list[tuple[Path, list[str], list[dict[str, str]]]], _link=os.link) -> None:
    temporary: list[tuple[Path, Path]] = []
    published: list[Path] = []
    try:
        for path, fields, rows in items:
            if path.exists() or path.is_symlink():
                raise ValueError("refusing to overwrite output")
            temporary.append((stage_csv(path, fields, rows), path))
        for staged, path in temporary:
            _link(staged, path)
            published.append(path)
    except FileExistsError as exc:
        for path in published:
            path.unlink(missing_ok=True)
        raise ValueError("refusing to overwrite output") from exc
    except Exception:
        for path in published:
            path.unlink(missing_ok=True)
        raise
    finally:
        for staged, _path in temporary:
            staged.unlink(missing_ok=True)


def write_csv(path: Path, fields: list[str], rows: list[dict[str, str]]) -> None:
    publish_csvs([(path, fields, rows)])


def private_directory(root: Path, relative: Path) -> Path:
    current = root
    for part in relative.parts:
        current /= part
        if current.exists() or current.is_symlink():
            if current.is_symlink() or not current.is_dir():
                raise ValueError("path escapes allowed root")
        else:
            current.mkdir(mode=0o700)
        current.chmod(0o700)
    return current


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


def recognize(run_dir: Path, limit: int, numeric_tuned: bool = False, numeric_ensemble: bool = False, _preflight=ensure_encrypted_workspace) -> tuple[Path, Path, int]:
    run_dir = _preflight(run_dir)
    run_dir.chmod(0o700)
    rows = load_manifest(run_dir, limit)
    profile = "numeric_ensemble" if numeric_ensemble else "numeric_tuned" if numeric_tuned else "baseline"
    output_path = run_dir / f"paddle_{profile}_predictions.local.csv"
    summary_path = run_dir / f"paddle_{profile}_summary.csv"
    if any(os.path.lexists(path) for path in (output_path, summary_path)):
        raise ValueError("refusing to overwrite output")

    recognizers: dict[tuple[str, int], Any] = {}
    prediction_cache: dict[tuple[Path, str, int], tuple[str, float, str]] = {}
    predictions: list[dict[str, str]] = []

    try:
        for row in rows:
            crop_path = resolve_within(run_dir, row["crop_path"])
            text, score, error, model_name, input_width, attempt, normalized_text = recognize_row(
                row,
                run_dir,
                crop_path,
                recognizers,
                prediction_cache,
                numeric_tuned or numeric_ensemble,
                numeric_ensemble,
            )

            predictions.append(
                {
                    "doc_id": row["doc_id"],
                    "page": row["page"],
                    "side": row["side"],
                    "field": row["field"],
                    "crop_path": row["crop_path"],
                    "model_name": model_name,
                    "input_width": str(input_width),
                    "attempt": attempt,
                    "pred_text": text,
                    "normalized_text": normalized_text,
                    "rec_score": f"{score:.6f}",
                    "pred_len": str(len(text.strip())),
                    "error": error,
                }
            )
    finally:
        for recognizer in recognizers.values():
            recognizer.close()

    summary_rows = summarize(rows, predictions)
    publish_csvs([
        (output_path, ["doc_id", "page", "side", "field", "crop_path", "model_name", "input_width", "attempt", "pred_text", "normalized_text", "rec_score", "pred_len", "error"], predictions),
        (summary_path, ["field", "count", "nonempty", "empty", "errors", "avg_score", "avg_pred_len", "digit_rows", "letter_rows", "avg_digits", "valid_numeric_shape", "labeled", "exact_matches", "exact_mismatches", "invalid_labels", "exact_match_accuracy"], summary_rows),
    ])

    return output_path, summary_path, len(predictions)


def recognize_row(
    row: dict[str, str],
    run_dir: Path,
    crop_path: Path,
    recognizers: dict[tuple[str, int], Any],
    prediction_cache: dict[tuple[Path, str, int], tuple[str, float, str]],
    numeric_tuned: bool,
    numeric_ensemble: bool,
) -> tuple[str, float, str, str, int, str, str]:
    field = row["field"]
    model_name, input_width = recognition_config(field, numeric_tuned)
    attempts = [("current", crop_path, model_name, input_width, False)]

    if numeric_ensemble and field in DATE_LINE_ATTEMPTS:
        for name, box, width in DATE_LINE_ATTEMPTS[field]:
            attempts.append((name, variant_crop_path(run_dir, row, name, box), DATE_LINE_MODEL, width, True))
    if numeric_ensemble and field == "citizen_id":
        name = "citizen_id_shifted_320"
        attempts.append((name, variant_crop_path(run_dir, row, name, CCCD_FALLBACK_BOX), model_name, input_width, False))

    fallback = ("", 0.0, "", model_name, input_width, "current", "")
    for attempt, path, attempt_model, attempt_width, date_line in attempts:
        text, score, error = cached_predict(path, attempt_model, attempt_width, recognizers, prediction_cache)
        normalized = normalize_numeric_text(field, text, date_line) if numeric_ensemble else ""
        current = (text, score, error, attempt_model, attempt_width, attempt, normalized)
        if attempt == "current":
            fallback = current
        if error == "" and has_valid_numeric_shape(field, normalized or text):
            return current
    return fallback


def cached_predict(
    path: Path,
    model_name: str,
    input_width: int,
    recognizers: dict[tuple[str, int], Any],
    prediction_cache: dict[tuple[Path, str, int], tuple[str, float, str]],
) -> tuple[str, float, str]:
    cache_key = (path, model_name, input_width)
    cached = prediction_cache.get(cache_key)
    if cached is not None:
        return cached

    key = (model_name, input_width)
    recognizer = recognizers.get(key)
    try:
        with redirect_stdout(StringIO()), redirect_stderr(StringIO()):
            if recognizer is None:
                from paddleocr import TextRecognition

                recognizer = TextRecognition(model_name=model_name, input_shape=(3, 48, input_width))
                recognizers[key] = recognizer
            result = list(recognizer.predict(str(path)))
        text, score = unpack_prediction(result[0]) if result else ("", 0.0)
        error = ""
    except Exception as exc:  # noqa: BLE001 - per-crop failure should not kill the batch.
        text, score, error = "", 0.0, type(exc).__name__

    prediction_cache[cache_key] = (text, score, error)
    return text, score, error


def variant_crop_path(run_dir: Path, row: dict[str, str], attempt: str, box: tuple[float, float, float, float]) -> Path:
    page_path = resolve_within(
        run_dir / "pages", f"{row['doc_id']}_p{int(row['page']):02d}_s{row['side']}.png"
    )
    relative = Path("_numeric_ensemble.local") / attempt / row["field"] / Path(row["crop_path"]).name
    output_path = resolve_within(run_dir, relative)
    if output_path.exists():
        if output_path.is_symlink() or not output_path.is_file():
            raise ValueError("path escapes allowed root")
        output_path.chmod(0o600)
        return output_path

    private_directory(run_dir, relative.parent)
    output_path = resolve_within(run_dir, relative)
    with Image.open(page_path) as image:
        crop = crop_box(image.convert("RGB"), box)
        fd, temporary = tempfile.mkstemp(prefix=".ocr-", suffix=".png", dir=output_path.parent)
        os.close(fd)
        try:
            crop.save(temporary)
            os.chmod(temporary, 0o600)
            os.link(temporary, output_path)
        except FileExistsError:
            output_path = resolve_within(run_dir, relative)
            if output_path.is_symlink() or not output_path.is_file():
                raise ValueError("path escapes allowed root")
            output_path.chmod(0o600)
        finally:
            Path(temporary).unlink(missing_ok=True)
    return output_path


def crop_box(image: Image.Image, box: tuple[float, float, float, float]) -> Image.Image:
    x1, y1, x2, y2 = box
    width, height = image.size
    return image.crop((int(width * x1), int(height * y1), int(width * x2), int(height * y2)))


def normalize_numeric_text(field: str, text: str, date_line: bool = False) -> str:
    groups = re.findall(r"\d+", text)
    digits = "".join(groups)

    if field in {"birth_day", "birth_month"}:
        small = [group for group in groups if 1 <= len(group) <= 2]
        if date_line:
            index = 0 if field == "birth_day" else 1
            return small[index] if len(small) > index else ""
        if 1 <= len(digits) <= 2:
            return digits
        return small[0] if small else ""

    if field == "birth_year":
        four_digit_groups = [group for group in groups if len(group) == 4]
        if four_digit_groups:
            return four_digit_groups[-1]
        if date_line and len(digits) >= 4:
            return digits[-4:]
        return digits if len(digits) == 4 else ""

    if field == "citizen_id":
        if len(digits) == 12:
            return digits
        twelve_digit_groups = [group for group in groups if len(group) == 12]
        return twelve_digit_groups[0] if twelve_digit_groups else ""

    return digits


def row_key(row: dict[str, str]) -> tuple[str, ...]:
    return tuple(row[field] for field in ROW_KEY_FIELDS)


def citizen_id_exact_match(
    manifest_rows: list[dict[str, str]], predictions: list[dict[str, str]]
) -> dict[str, str]:
    prediction_by_key = {row_key(row): row for row in predictions}
    labeled = exact_matches = exact_mismatches = invalid_labels = 0

    for row in manifest_rows:
        if row["field"] != "citizen_id" or row.get("label", "") == "":
            continue

        label = row["label"]
        if CCCD_LABEL_PATTERN.fullmatch(label) is None:
            invalid_labels += 1
            continue

        labeled += 1
        prediction = prediction_by_key.get(row_key(row))
        predicted_text = ""
        if prediction is not None:
            predicted_text = prediction.get("normalized_text") or normalize_numeric_text(
                "citizen_id", prediction.get("pred_text", "")
            )
        if predicted_text == label:
            exact_matches += 1
        else:
            exact_mismatches += 1

    return {
        "labeled": str(labeled),
        "exact_matches": str(exact_matches),
        "exact_mismatches": str(exact_mismatches),
        "invalid_labels": str(invalid_labels),
        "exact_match_accuracy": f"{exact_matches / labeled:.4f}" if labeled else "n/a",
    }


def summarize(
    manifest_rows: list[dict[str, str]], predictions: list[dict[str, str]]
) -> list[dict[str, str]]:
    groups: dict[str, list[dict[str, str]]] = defaultdict(list)
    for row in predictions:
        groups[row["field"]].append(row)

    citizen_id_metrics = citizen_id_exact_match(manifest_rows, predictions)
    summary = []
    for field in sorted(groups):
        rows = groups[field]
        scores = [float(row["rec_score"]) for row in rows if not row["error"]]
        lengths = [int(row["pred_len"]) for row in rows if not row["error"]]
        digit_counts = [len(re.findall(r"\d", shape_text(row))) for row in rows if not row["error"]]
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
                "valid_numeric_shape": str(sum(1 for row in rows if has_valid_numeric_shape(field, shape_text(row)))),
                "labeled": citizen_id_metrics["labeled"] if field == "citizen_id" else "",
                "exact_matches": citizen_id_metrics["exact_matches"] if field == "citizen_id" else "",
                "exact_mismatches": citizen_id_metrics["exact_mismatches"] if field == "citizen_id" else "",
                "invalid_labels": citizen_id_metrics["invalid_labels"] if field == "citizen_id" else "",
                "exact_match_accuracy": citizen_id_metrics["exact_match_accuracy"] if field == "citizen_id" else "",
            }
        )
    return summary


def shape_text(row: dict[str, str]) -> str:
    return row.get("normalized_text") or row["pred_text"]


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
    print(
        "field,count,nonempty,empty,errors,avg_score,avg_pred_len,digit_rows,letter_rows,"
        "avg_digits,valid_numeric_shape,labeled,exact_matches,exact_mismatches,invalid_labels,"
        "exact_match_accuracy"
    )
    for row in rows:
        print(
            f"{row['field']},{row['count']},{row['nonempty']},{row['empty']},"
            f"{row['errors']},{row['avg_score']},{row['avg_pred_len']},"
            f"{row['digit_rows']},{row['letter_rows']},{row['avg_digits']},{row['valid_numeric_shape']},"
            f"{row['labeled']},{row['exact_matches']},{row['exact_mismatches']},"
            f"{row['invalid_labels']},{row['exact_match_accuracy']}"
        )


def self_test() -> None:
    assert normalize_numeric_text("birth_day", "day 12 month 3 year 2000", True) == "12"
    assert normalize_numeric_text("birth_month", "day 12 month 3 year 2000", True) == "3"
    assert normalize_numeric_text("birth_year", "day 12 month 3 year 2000", True) == "2000"
    assert normalize_numeric_text("citizen_id", "id 012345678901") == "012345678901"

    safe_root = ROOT / "synthetic-safe-root"
    assert resolve_within(safe_root, "nested/crop.png") == (safe_root / "nested/crop.png").resolve()
    try:
        resolve_within(safe_root, "../escape.png")
    except ValueError:
        pass
    else:
        raise AssertionError("path escape was not rejected")

    exact_label = "0" * 11 + "1"
    mismatch_label = "0" * 11 + "2"
    manifest_rows = [
        {
            "doc_id": f"doc{index}",
            "page": "1",
            "side": "1",
            "field": "citizen_id",
            "crop_path": f"crop{index}.png",
            "label": label,
        }
        for index, label in enumerate((exact_label, mismatch_label, "invalid", ""), start=1)
    ]
    predicted_values = (exact_label, "0" * 11 + "3", "", "")
    predictions = []
    for index, (row, predicted_value) in enumerate(zip(manifest_rows, predicted_values, strict=True)):
        prediction = {field: row[field] for field in ROW_KEY_FIELDS}
        prediction["normalized_text"] = predicted_value if index == 0 else ""
        prediction["pred_text"] = predicted_value
        predictions.append(prediction)
    assert citizen_id_exact_match(manifest_rows, predictions) == {
        "labeled": "2",
        "exact_matches": "1",
        "exact_mismatches": "1",
        "invalid_labels": "1",
        "exact_match_accuracy": "0.5000",
    }

    with tempfile.TemporaryDirectory() as temporary:
        root = Path(temporary); blocked = root / "blocked"; blocked.mkdir()
        try:
            recognize(blocked, 0, _preflight=lambda _path: (_ for _ in ()).throw(ValueError("workspace encryption proof failed")))
            assert False
        except ValueError:
            pass
        assert not any(blocked.iterdir())

        run_dir = root / "run"; crop_dir = run_dir / "crops" / "probe"; crop_dir.mkdir(parents=True)
        image_path = crop_dir / "probe.png"
        image = Image.new("RGB", (700, 120), "white")
        draw = ImageDraw.Draw(image); font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 42)
        draw.text((20, 34), "Probe 012345", fill="black", font=font); image.save(image_path)
        pages = run_dir / "pages"; pages.mkdir(); image.save(pages / "doc0000_p01_s1.png")
        with (run_dir / "review_manifest.csv").open("w", encoding="utf-8", newline="") as handle:
            writer = csv.DictWriter(handle, fieldnames=["doc_id", "page", "side", "field", "crop_path", "label"])
            writer.writeheader(); writer.writerow({"doc_id": "doc0000", "page": "1", "side": "1", "field": "probe", "crop_path": "crops/probe/probe.png", "label": ""})

        output_path, summary_path, count = recognize(run_dir, 0, _preflight=lambda path: path.resolve())
        assert count == 1 and run_dir.stat().st_mode & 0o777 == 0o700 and output_path.stat().st_mode & 0o777 == summary_path.stat().st_mode & 0o777 == 0o600
        with output_path.open(encoding="utf-8", newline="") as handle:
            prediction = next(csv.DictReader(handle))
        assert "Probe" in prediction["pred_text"] and "012345" in prediction["pred_text"].replace(" ", "")
        try:
            recognize(run_dir, 0, _preflight=lambda path: path.resolve())
            assert False
        except ValueError:
            pass
        try:
            write_csv(output_path, ["probe"], [])
            assert False
        except ValueError:
            pass
        target = root / "target.csv"; target.write_text("unchanged"); link = run_dir / "linked.csv"; link.symlink_to(target)
        try:
            write_csv(link, ["probe"], [])
            assert False
        except ValueError:
            pass
        assert target.read_text() == "unchanged"
        first, second = run_dir / "set-a.csv", run_dir / "set-b.csv"
        try:
            publish_csvs([(first, ["value"], [{"value": "a"}]), (second, ["value"], [{"value": "b"}])], lambda source, path: os.link(source, path) if path == first else (_ for _ in ()).throw(OSError("publish failed")))
            assert False
        except OSError:
            pass
        assert not first.exists() and not second.exists() and not any(path.name.startswith(".ocr-") for path in run_dir.iterdir())
        row = {"doc_id": "doc0000", "page": "1", "side": "1", "field": "probe", "crop_path": "crops/probe/probe.png"}
        variant = variant_crop_path(run_dir, row, "valid", (0.1, 0.1, 0.9, 0.9))
        assert variant.stat().st_mode & 0o777 == 0o600 and all(path.stat().st_mode & 0o777 == 0o700 for path in (run_dir / "_numeric_ensemble.local", run_dir / "_numeric_ensemble.local" / "valid", run_dir / "_numeric_ensemble.local" / "valid" / "probe"))
        variant.unlink(); variant.mkdir()
        try:
            variant_crop_path(run_dir, row, "valid", (0.1, 0.1, 0.9, 0.9))
            assert False
        except ValueError:
            pass
        variant.rmdir()
        outside = root / "outside"; outside.mkdir(); (run_dir / "_numeric_ensemble.local" / "evil").symlink_to(outside, target_is_directory=True)
        try:
            variant_crop_path(run_dir, row, "evil", (0.1, 0.1, 0.9, 0.9))
            assert False
        except ValueError:
            pass
        assert not any(outside.iterdir())
        print_summary(summary_path)
    print("OK self-test passed.")


def main() -> None:
    args = parse_args()
    started = time.perf_counter()

    if args.self_test:
        self_test()
        return

    run_dir = args.run or latest_run()
    _, summary_path, count = recognize(
        run_dir,
        args.limit,
        numeric_tuned=args.numeric_tuned,
        numeric_ensemble=args.numeric_ensemble,
    )
    elapsed = time.perf_counter() - started
    print_summary(summary_path)
    print(f"OK recognized {count} crop(s) in {elapsed:.1f}s.")
    print(f"Profile: {'numeric-ensemble' if args.numeric_ensemble else 'numeric-tuned' if args.numeric_tuned else 'baseline'}")
    print("Predictions saved locally.")
    print("Prediction text is local-only; do not commit or paste it.")


def error_message(exc: Exception) -> str:
    if isinstance(exc, OSError):
        return "operating system error"
    message = str(exc)
    return message if "/" not in message and "\\" not in message else "operation failed"


if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, RuntimeError) as exc:
        print(f"error: {error_message(exc)}")
        raise SystemExit(2)
