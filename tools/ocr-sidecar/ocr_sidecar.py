#!/usr/bin/env python3
from __future__ import annotations

import argparse
import importlib.util
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path
from typing import Any

try:
    from PIL import Image, ImageDraw, ImageFont
except ModuleNotFoundError:  # pragma: no cover - Pillow is installed on this machine, but keep the boundary honest.
    Image = None  # type: ignore[assignment]
    ImageDraw = None  # type: ignore[assignment]
    ImageFont = None  # type: ignore[assignment]


SIDECAR_VERSION = "0.1"
ENGINE = {
    "sidecar_version": SIDECAR_VERSION,
    "ocr_recognizer": "vietocr-seq2seq",
    "layout_engine": "deepdoc-dla",
    "table_engine": "deepdoc-tsr",
}

SUPPORTED_EXTENSIONS = {".pdf", ".png", ".jpg", ".jpeg"}
RAGFLOW_DEEPDOC_ENV = "RAGFLOW_DEEPDOC_ROOT"
RAGFLOW_DEEPDOC_MODEL_ENV = "RAGFLOW_DEEPDOC_MODEL_DIR"
VIETOCR_CONFIG_ENV = "VIETOCR_CONFIG_PATH"
VIETOCR_WEIGHTS_ENV = "VIETOCR_WEIGHTS_PATH"

_DEEPDOC_TEXT_DETECTOR: Any | None = None
_VIETOCR_PREDICTOR: Any | None = None

DEMO_ROWS = [
    {
        "row_number_hint": 1,
        "full_name_raw": "Nguyen Van A",
        "citizen_id_raw": None,
        "legacy_birth_raw": "1965",
        "legacy_current_address_raw": "Phuong Nhieu Loc",
        "legacy_phone_raw": "0900000000",
        "legacy_rank_raw": "Dai ta",
        "legacy_title_raw": "Can bo huu tri",
        "legacy_former_unit_raw": "Don vi X",
        "sheet1_cells": [
            {"column_letter": "A", "header": "STT", "is_required": True, "value": "1"},
            {"column_letter": "B", "header": "Họ và tên*", "is_required": True, "value": "Nguyen Van A"},
            {"column_letter": "C", "header": "CCCD", "is_required": False, "value": None},
            {"column_letter": "E", "header": "Năm sinh", "is_required": False, "value": "1965"},
            {"column_letter": "AF", "header": "Địa chỉ hiện nay", "is_required": False, "value": "Phuong Nhieu Loc"},
            {"column_letter": "AS", "header": "Cấp bậc", "is_required": False, "value": "Dai ta"},
            {"column_letter": "AU", "header": "Chức vụ", "is_required": False, "value": "Can bo huu tri"},
            {"column_letter": "AW", "header": "Đơn vị trước khi nghỉ hưu", "is_required": False, "value": "Don vi X"},
        ],
        "ocr_meta": {
            "page_number": 1,
            "table_id": "t1",
            "bbox": [48, 128, 1712, 302],
            "confidence": 0.92,
            "candidates": {
                "full_name_raw": ["Nguyen Van A"],
                "legacy_birth_raw": ["1965"],
                "legacy_current_address_raw": ["Phuong Nhieu Loc"],
            },
        },
        "warnings": ["missing_citizen_id", "low_confidence_title"],
        "source_text": "1 Nguyen Van A | 1965 | Dai ta | Can bo huu tri | Don vi X | Phuong Nhieu Loc | 0900000000",
    },
    {
        "row_number_hint": 2,
        "full_name_raw": "Tran Thi B",
        "citizen_id_raw": "079123456789",
        "legacy_birth_raw": "1967",
        "legacy_current_address_raw": "Phuong Ben Nghe",
        "legacy_phone_raw": "0911111111",
        "legacy_rank_raw": "Thuong ta",
        "legacy_title_raw": "Pho truong phong",
        "legacy_former_unit_raw": "Don vi Y",
        "sheet1_cells": [
            {"column_letter": "A", "header": "STT", "is_required": True, "value": "2"},
            {"column_letter": "B", "header": "Họ và tên*", "is_required": True, "value": "Tran Thi B"},
            {"column_letter": "C", "header": "CCCD", "is_required": False, "value": "079123456789"},
            {"column_letter": "E", "header": "Năm sinh", "is_required": False, "value": "1967"},
            {"column_letter": "AF", "header": "Địa chỉ hiện nay", "is_required": False, "value": "Phuong Ben Nghe"},
            {"column_letter": "AS", "header": "Cấp bậc", "is_required": False, "value": "Thuong ta"},
            {"column_letter": "AU", "header": "Chức vụ", "is_required": False, "value": "Pho truong phong"},
            {"column_letter": "AW", "header": "Đơn vị trước khi nghỉ hưu", "is_required": False, "value": "Don vi Y"},
        ],
        "ocr_meta": {
            "page_number": 1,
            "table_id": "t1",
            "bbox": [48, 334, 1712, 508],
            "confidence": 0.95,
            "candidates": {
                "full_name_raw": ["Tran Thi B"],
                "citizen_id_raw": ["079123456789"],
            },
        },
        "warnings": [],
        "source_text": "2 Tran Thi B | 079123456789 | 1967 | Thuong ta | Pho truong phong | Don vi Y | Phuong Ben Nghe | 0911111111",
    },
]

DEMO_PAGES = [
    {
        "page_number": 1,
        "parse_mode": "ocr",
        "plain_text": "Nguyen Van A\nTran Thi B\nLocal synthetic personnel list demo",
        "warnings": [],
    }
]


def _engine_block() -> dict[str, str]:
    return dict(ENGINE)


def _error_response(request_id: str, errors: list[str], warnings: list[str] | None = None, source_kind: str | None = None) -> dict[str, Any]:
    response = {
        "request_id": request_id,
        "status": "error",
        "engine": _engine_block(),
        "source_kind": source_kind or "unknown",
        "pages": [],
        "draft_rows": [],
        "warnings": warnings or [],
        "errors": errors,
    }
    return response


def _ok_response(request_id: str, source_kind: str, pages: list[dict[str, Any]], draft_rows: list[dict[str, Any]], warnings: list[str] | None = None) -> dict[str, Any]:
    return {
        "request_id": request_id,
        "status": "ok",
        "source_kind": source_kind,
        "engine": _engine_block(),
        "pages": pages,
        "draft_rows": draft_rows,
        "warnings": warnings or [],
        "errors": [],
    }


def _manifest_path(source_path: Path) -> Path:
    return source_path.with_name(f"{source_path.name}.ocr.json")


def _load_json(path: Path) -> dict[str, Any]:
    with path.open("r", encoding="utf-8") as handle:
        return json.load(handle)


def _dump_json(path: Path, payload: dict[str, Any]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8") as handle:
        json.dump(payload, handle, ensure_ascii=False, indent=2)
        handle.write("\n")


def _read_request(stream: Any) -> dict[str, Any]:
    raw = stream.read()
    if isinstance(raw, bytes):
        raw = raw.decode("utf-8")
    raw = raw.strip()
    if not raw:
        raise ValueError("empty_request")
    return json.loads(raw)


def _normalize_request(raw: dict[str, Any]) -> tuple[dict[str, Any] | None, list[str]]:
    errors: list[str] = []

    request_id = raw.get("request_id")
    if not isinstance(request_id, str) or not request_id:
        errors.append("missing_request_id")

    source_path_value = raw.get("source_path")
    if not isinstance(source_path_value, str) or not source_path_value:
        errors.append("missing_source_path")
        source_path = None
    else:
        source_path = Path(source_path_value)
        if not source_path.is_absolute():
            errors.append("source_path_must_be_absolute")

    mode = raw.get("mode", "auto")
    if mode not in {"auto", "native_text", "ocr"}:
        errors.append("invalid_mode")

    max_pages = raw.get("max_pages", 20)
    max_rows = raw.get("max_rows", 200)
    if not isinstance(max_pages, int) or max_pages < 1:
        errors.append("invalid_max_pages")
    if not isinstance(max_rows, int) or max_rows < 1:
        errors.append("invalid_max_rows")

    lang = raw.get("lang", "vi")
    if not isinstance(lang, str) or not lang:
        errors.append("invalid_lang")

    prefer_gpu = raw.get("prefer_gpu", False)
    emit_debug_artifacts = raw.get("emit_debug_artifacts", False)
    if not isinstance(prefer_gpu, bool):
        errors.append("invalid_prefer_gpu")
    if not isinstance(emit_debug_artifacts, bool):
        errors.append("invalid_emit_debug_artifacts")

    if errors:
        return None, errors

    return {
        "request_id": request_id,
        "source_path": source_path,
        "mode": mode,
        "max_pages": max_pages,
        "max_rows": max_rows,
        "lang": lang,
        "prefer_gpu": prefer_gpu,
        "emit_debug_artifacts": emit_debug_artifacts,
    }, []


def _source_kind_for_extension(extension: str) -> str:
    if extension == ".pdf":
        return "pdf-scan"
    if extension in {".png", ".jpg", ".jpeg"}:
        return "image"
    return "unknown"


def _select_fixture_payload(source_path: Path) -> dict[str, Any] | None:
    manifest = _manifest_path(source_path)
    if manifest.exists():
        return _load_json(manifest)

    stem = source_path.stem.lower()
    if stem in {"qndb-ocr-demo", "ocr-demo", "local-ocr-demo"}:
        return {
            "source_kind": _source_kind_for_extension(source_path.suffix.lower()),
            "pages": DEMO_PAGES,
            "draft_rows": DEMO_ROWS,
            "warnings": [],
            "errors": [],
        }

    return None


def _module_available(name: str) -> bool:
    return importlib.util.find_spec(name) is not None


def _repo_root() -> Path:
    return Path(__file__).resolve().parents[2]


def _tesseract_languages() -> list[str]:
    if shutil.which("tesseract") is None:
        return []
    completed = subprocess.run(
        ["tesseract", "--list-langs"],
        check=False,
        capture_output=True,
        text=True,
    )
    if completed.returncode != 0:
        return []
    return [line.strip() for line in completed.stdout.splitlines()[1:] if line.strip()]


def _ragflow_deepdoc_root() -> Path | None:
    configured = os.environ.get(RAGFLOW_DEEPDOC_ENV)
    if not configured:
        return None
    root = Path(configured).expanduser().resolve()
    return root if root.exists() else None


def _ragflow_model_dir(root: Path | None) -> Path | None:
    configured = os.environ.get(RAGFLOW_DEEPDOC_MODEL_ENV)
    if configured:
        model_dir = Path(configured).expanduser().resolve()
        return model_dir if model_dir.exists() else None
    if root is None:
        return None
    model_dir = root / "rag" / "res" / "deepdoc"
    return model_dir if model_dir.exists() else None


def _vietocr_config_path() -> Path | None:
    configured = os.environ.get(VIETOCR_CONFIG_ENV)
    if configured:
        return Path(configured).expanduser().resolve()
    default = _repo_root() / ".ocr-backends" / "vietocr" / "config.yml"
    return default


def _vietocr_weights_path() -> Path | None:
    configured = os.environ.get(VIETOCR_WEIGHTS_ENV)
    if configured:
        return Path(configured).expanduser().resolve()
    default = _repo_root() / ".ocr-backends" / "vietocr" / "vgg_transformer.pth"
    return default


def _ragflow_file_checks(root: Path | None) -> dict[str, bool]:
    if root is None:
        return {
            "deepdoc_ocr_cli": False,
            "deepdoc_recognizer_cli": False,
            "deepdoc_parser_dir": False,
        }

    return {
        "deepdoc_ocr_cli": (root / "deepdoc" / "vision" / "t_ocr.py").exists(),
        "deepdoc_recognizer_cli": (root / "deepdoc" / "vision" / "t_recognizer.py").exists(),
        "deepdoc_parser_dir": (root / "deepdoc" / "parser").is_dir(),
    }


def _python_probe(code: str) -> bool:
    completed = subprocess.run(
        [sys.executable, "-c", code],
        check=False,
        capture_output=True,
        text=True,
    )
    return completed.returncode == 0


def _module_available_with_path(name: str, root: Path | None) -> bool:
    if root is None:
        return False
    code = f"import sys; sys.path.insert(0, {str(root)!r}); import {name}"
    return _python_probe(code)


def _deepdoc_ocr_direct_import_available(root: Path | None) -> bool:
    if root is None:
        return False
    ocr_path = root / "deepdoc" / "vision" / "ocr.py"
    if not ocr_path.exists():
        return False
    code = f"""
import importlib.util
import sys
import types
from pathlib import Path
root = Path({str(root)!r})
settings = types.ModuleType("common.settings")
settings.PARALLEL_DEVICES = 0
sys.modules["common.settings"] = settings
deepdoc_pkg = types.ModuleType("deepdoc")
deepdoc_pkg.__path__ = [str(root / "deepdoc")]
sys.modules["deepdoc"] = deepdoc_pkg
vision_pkg = types.ModuleType("deepdoc.vision")
vision_pkg.__path__ = [str(root / "deepdoc" / "vision")]
sys.modules["deepdoc.vision"] = vision_pkg
spec = importlib.util.spec_from_file_location("deepdoc.vision.ocr", root / "deepdoc" / "vision" / "ocr.py")
module = importlib.util.module_from_spec(spec)
sys.modules["deepdoc.vision.ocr"] = module
spec.loader.exec_module(module)
"""
    return _python_probe(code)


def _vietocr_import_available() -> bool:
    return _python_probe("from vietocr.tool.config import Cfg; from vietocr.tool.predictor import Predictor")


def backend_doctor() -> dict[str, Any]:
    ragflow_root = _ragflow_deepdoc_root()
    ragflow_model_dir = _ragflow_model_dir(ragflow_root)
    vietocr_config = _vietocr_config_path()
    vietocr_weights = _vietocr_weights_path()
    tesseract_languages = _tesseract_languages()
    ragflow_files = _ragflow_file_checks(ragflow_root)
    checks = {
        "pillow": Image is not None and ImageDraw is not None,
        "pdftotext": shutil.which("pdftotext") is not None,
        "pdftoppm": shutil.which("pdftoppm") is not None,
        "tesseract": shutil.which("tesseract") is not None,
        "tesseract_vie": "vie" in tesseract_languages,
        "vietocr": _module_available("vietocr"),
        "vietocr_import": _vietocr_import_available(),
        "vietocr_config": str(vietocr_config) if vietocr_config is not None and vietocr_config.exists() else None,
        "vietocr_weights": str(vietocr_weights) if vietocr_weights is not None and vietocr_weights.exists() else None,
        "ragflow_deepdoc_root": str(ragflow_root) if ragflow_root is not None else None,
        "ragflow_deepdoc_root_env": RAGFLOW_DEEPDOC_ENV,
        "ragflow_deepdoc_model_dir": str(ragflow_model_dir) if ragflow_model_dir is not None else None,
        "ragflow_deepdoc_model_dir_env": RAGFLOW_DEEPDOC_MODEL_ENV,
        **ragflow_files,
        "deepdoc_import": _module_available_with_path("deepdoc", ragflow_root),
        "rag_import": _module_available_with_path("rag", ragflow_root),
        "deepdoc_ocr_direct_import": _deepdoc_ocr_direct_import_available(ragflow_root),
        "deepdoc_det_model": (ragflow_model_dir / "det.onnx").exists() if ragflow_model_dir is not None else False,
        "deepdoc_layout_model": (ragflow_model_dir / "layout.onnx").exists() if ragflow_model_dir is not None else False,
        "deepdoc_tsr_model": (ragflow_model_dir / "tsr.onnx").exists() if ragflow_model_dir is not None else False,
    }
    errors = []
    if not checks["vietocr"]:
        errors.append("missing_vietocr")
    if not checks["vietocr_import"]:
        errors.append("missing_vietocr_import")
    if checks["vietocr_config"] is None:
        errors.append("missing_vietocr_config")
    if checks["vietocr_weights"] is None:
        errors.append("missing_vietocr_weights")
    if checks["ragflow_deepdoc_root"] is None:
        errors.append("missing_ragflow_deepdoc_root")
    for name, ok in ragflow_files.items():
        if not ok:
            errors.append(f"missing_{name}")
    if not checks["deepdoc_ocr_direct_import"]:
        errors.append("missing_deepdoc_ocr_direct_import")
    if checks["ragflow_deepdoc_model_dir"] is None:
        errors.append("missing_ragflow_deepdoc_model_dir")
    if not checks["deepdoc_det_model"]:
        errors.append("missing_deepdoc_det_model")

    return {
        "status": "ok" if not errors else "error",
        "engine": _engine_block(),
        "checks": checks,
        "errors": errors,
        "warnings": [] if not errors else ["synthetic_manifest_mode_still_available"],
    }


def _real_backend_missing_response(request_id: str, source_kind: str) -> dict[str, Any]:
    doctor = backend_doctor()
    errors = list(doctor["errors"])
    if not errors:
        errors.append("real_backend_not_ready")
    return _error_response(
        request_id,
        errors,
        warnings=[
            "manifest-backed synthetic fixtures work",
            "configure local VietOCR weights and RAGFlow DeepDoc models before non-manifest files",
        ],
        source_kind=source_kind,
    )


def _load_deepdoc_ocr_module(root: Path) -> Any:
    import importlib.util
    import types

    settings = types.ModuleType("common.settings")
    settings.PARALLEL_DEVICES = 0
    sys.modules["common.settings"] = settings

    if "deepdoc" not in sys.modules:
        deepdoc_pkg = types.ModuleType("deepdoc")
        deepdoc_pkg.__path__ = [str(root / "deepdoc")]
        sys.modules["deepdoc"] = deepdoc_pkg
    vision_pkg = types.ModuleType("deepdoc.vision")
    vision_pkg.__path__ = [str(root / "deepdoc" / "vision")]
    sys.modules["deepdoc.vision"] = vision_pkg

    spec = importlib.util.spec_from_file_location(
        "deepdoc.vision.ocr",
        root / "deepdoc" / "vision" / "ocr.py",
    )
    if spec is None or spec.loader is None:
        raise RuntimeError("deepdoc_ocr_module_not_found")
    module = importlib.util.module_from_spec(spec)
    sys.modules["deepdoc.vision.ocr"] = module
    spec.loader.exec_module(module)
    return module


def _load_deepdoc_detector(root: Path, model_dir: Path) -> Any:
    global _DEEPDOC_TEXT_DETECTOR
    if _DEEPDOC_TEXT_DETECTOR is None:
        module = _load_deepdoc_ocr_module(root)
        _DEEPDOC_TEXT_DETECTOR = module.TextDetector(str(model_dir))
    return _DEEPDOC_TEXT_DETECTOR


def _load_vietocr_predictor(prefer_gpu: bool) -> Any:
    global _VIETOCR_PREDICTOR
    if _VIETOCR_PREDICTOR is not None:
        return _VIETOCR_PREDICTOR

    config_path = _vietocr_config_path()
    weights_path = _vietocr_weights_path()
    if config_path is None or not config_path.exists():
        raise RuntimeError("missing_vietocr_config")
    if weights_path is None or not weights_path.exists():
        raise RuntimeError("missing_vietocr_weights")

    from vietocr.tool.config import Cfg
    from vietocr.tool.predictor import Predictor

    config = Cfg.load_config_from_file(str(config_path))
    config["weights"] = str(weights_path)
    config["quiet"] = True
    if isinstance(config.get("cnn"), dict):
        config["cnn"]["pretrained"] = False

    device = "cpu"
    if prefer_gpu:
        try:
            import torch

            if torch.cuda.is_available():
                device = "cuda:0"
        except Exception:
            device = "cpu"
    config["device"] = device
    _VIETOCR_PREDICTOR = Predictor(config)
    return _VIETOCR_PREDICTOR


def _render_pdf_pages(source_path: Path, max_pages: int) -> list[Any]:
    if shutil.which("pdftoppm") is None:
        raise RuntimeError("missing_pdftoppm")
    with tempfile.TemporaryDirectory(prefix="ocr-pages-") as tmp:
        output_prefix = Path(tmp) / "page"
        completed = subprocess.run(
            ["pdftoppm", "-png", "-r", "216", "-f", "1", "-l", str(max_pages), str(source_path), str(output_prefix)],
            check=False,
            capture_output=True,
            text=True,
        )
        if completed.returncode != 0:
            raise RuntimeError("pdf_render_failed")
        pages = []
        for path in sorted(Path(tmp).glob("page-*.png")):
            with Image.open(path) as image:
                pages.append(image.convert("RGB").copy())
        return pages


def _load_source_pages(source_path: Path, max_pages: int) -> list[Any]:
    if Image is None:
        raise RuntimeError("missing_pillow")
    if source_path.suffix.lower() == ".pdf":
        return _render_pdf_pages(source_path, max_pages)
    with Image.open(source_path) as image:
        return [image.convert("RGB")]


def _extract_native_pdf_text(source_path: Path, max_pages: int) -> list[str] | None:
    if shutil.which("pdftotext") is None:
        return None
    completed = subprocess.run(
        ["pdftotext", "-layout", "-f", "1", "-l", str(max_pages), str(source_path), "-"],
        check=False,
        capture_output=True,
        text=True,
    )
    if completed.returncode != 0 or not completed.stdout.strip():
        return None
    return [page.strip() for page in completed.stdout.split("\f") if page.strip()]


def _box_rect(box: Any) -> list[float]:
    xs = [float(point[0]) for point in box]
    ys = [float(point[1]) for point in box]
    return [min(xs), min(ys), max(xs), max(ys)]


def _crop_box(image_np: Any, box: Any) -> Any | None:
    import cv2
    import numpy as np

    points = np.array(box, dtype="float32")
    width = int(max(np.linalg.norm(points[0] - points[1]), np.linalg.norm(points[2] - points[3])))
    height = int(max(np.linalg.norm(points[0] - points[3]), np.linalg.norm(points[1] - points[2])))
    if width < 2 or height < 2:
        return None
    target = np.float32([[0, 0], [width, 0], [width, height], [0, height]])
    matrix = cv2.getPerspectiveTransform(points, target)
    crop = cv2.warpPerspective(image_np, matrix, (width, height), borderMode=cv2.BORDER_REPLICATE, flags=cv2.INTER_CUBIC)
    return Image.fromarray(crop)


def _sort_boxes(boxes: Any) -> list[Any]:
    return sorted(boxes, key=lambda box: (float(box[0][1]), float(box[0][0])))


def _mean_probability(probability: Any) -> float | None:
    if probability is None:
        return None
    try:
        if hasattr(probability, "detach"):
            probability = probability.detach().cpu()
        if hasattr(probability, "mean"):
            return float(probability.mean().item())
        values = [float(item) for item in probability]
        return sum(values) / len(values) if values else None
    except Exception:
        return None


def _detect_and_recognize_page(image: Any, detector: Any, predictor: Any, page_number: int) -> list[dict[str, Any]]:
    import numpy as np

    image_np = np.array(image)
    boxes, _elapsed = detector(image_np)
    if boxes is None:
        return []

    items: list[dict[str, Any]] = []
    for box in _sort_boxes(boxes):
        crop = _crop_box(image_np, box)
        if crop is None:
            continue
        try:
            text, probability = predictor.predict(crop, return_prob=True)
        except Exception:
            text = predictor.predict(crop)
            probability = None
        text = _clean_text(text)
        if not text:
            continue
        rect = _box_rect(box)
        items.append(
            {
                "page_number": page_number,
                "text": text,
                "bbox": rect,
                "confidence": _mean_probability(probability),
            }
        )
    return items


def _clean_text(value: Any) -> str:
    return re.sub(r"\s+", " ", str(value or "")).strip()


def _group_items_into_lines(items: list[dict[str, Any]]) -> list[dict[str, Any]]:
    lines: list[dict[str, Any]] = []
    for item in sorted(items, key=lambda candidate: (candidate["bbox"][1], candidate["bbox"][0])):
        top = item["bbox"][1]
        bottom = item["bbox"][3]
        center = (top + bottom) / 2
        height = max(bottom - top, 1)
        line = next(
            (
                candidate
                for candidate in lines
                if abs(candidate["center"] - center) <= max(12, min(candidate["height"], height) * 0.75)
            ),
            None,
        )
        if line is None:
            lines.append({"center": center, "height": height, "items": [item]})
        else:
            line["items"].append(item)
            line["center"] = (line["center"] + center) / 2
            line["height"] = max(line["height"], height)

    result = []
    for line in sorted(lines, key=lambda candidate: candidate["center"]):
        line_items = sorted(line["items"], key=lambda candidate: candidate["bbox"][0])
        text = " | ".join(item["text"] for item in line_items)
        result.append(
            {
                "items": line_items,
                "segments": [item["text"] for item in line_items],
                "text": text,
                "bbox": [
                    min(item["bbox"][0] for item in line_items),
                    min(item["bbox"][1] for item in line_items),
                    max(item["bbox"][2] for item in line_items),
                    max(item["bbox"][3] for item in line_items),
                ],
                "confidence": _average([item.get("confidence") for item in line_items]),
            }
        )
    return result


def _average(values: list[float | None]) -> float | None:
    clean = [float(value) for value in values if value is not None]
    return sum(clean) / len(clean) if clean else None


def _split_segments(segments: list[str]) -> list[str]:
    if len(segments) == 1 and re.search(r"[\|\[\]]", segments[0]):
        return [_clean_text(segment) for segment in re.split(r"[\|\[\]]+", segments[0]) if _clean_text(segment)]
    if len(segments) == 1 and re.search(r"\s{2,}", segments[0]):
        return [_clean_text(segment) for segment in re.split(r"\s{2,}", segments[0]) if _clean_text(segment)]
    return [_clean_text(segment) for segment in segments if _clean_text(segment)]


def _contains_any(text: str, values: list[str]) -> bool:
    folded = text.casefold()
    return any(value.casefold() in folded for value in values)


def _is_header_or_section(text: str) -> bool:
    return _contains_any(
        text,
        [
            "họ và tên",
            "ho va ten",
            "ngày sinh",
            "năm sinh",
            "nam sinh",
            "chức vụ",
            "chuc vu",
            "cấp bậc",
            "cap bac",
            "địa chỉ",
            "dia chi",
            "số điện thoại",
            "sdt",
            "danh sách",
            "bang danh sach",
            "cộng hòa",
            "quân nhân",
            "local ocr",
            "ocrdemo",
            "demo",
        ],
    )


def _looks_like_name(text: str) -> bool:
    if _is_header_or_section(text):
        return False
    if re.search(r"\d", text):
        return False
    words = [word for word in re.split(r"\s+", text) if word]
    return 2 <= len(words) <= 7 and all(re.search(r"[A-Za-zÀ-ỹ]", word) for word in words)


def _extract_citizen_id(text: str) -> str | None:
    for raw in re.findall(r"\d[\d\s.\-]{10,}\d", text):
        digits = re.sub(r"\D", "", raw)
        if len(digits) == 12:
            return digits
    return None


def _extract_phone(text: str) -> str | None:
    for raw in re.findall(r"\d[\d\s.\-]{8,}\d", text):
        digits = re.sub(r"\D", "", raw)
        if not digits.startswith("0"):
            continue
        if 10 <= len(digits) <= 11:
            return digits
        if len(digits) > 12:
            return digits[:10]
    return None


def _extract_birth(text: str) -> str | None:
    date_match = re.search(r"(?<!\d)([0-3]?\d[/-][01]?\d[/-](?:19|20)\d{2})(?!\d)", text)
    if date_match:
        return date_match.group(1)
    year_match = re.search(r"(?<!\d)((?:19|20)\d{2})(?!\d)", text)
    return year_match.group(1) if year_match else None


RANK_VALUES = [
    "Đại tướng",
    "Thượng tướng",
    "Trung tướng",
    "Thiếu tướng",
    "Đại tá",
    "Thượng tá",
    "Trung tá",
    "Thiếu tá",
    "Đại úy",
    "Thượng úy",
    "Trung úy",
    "Thiếu úy",
]

RANK_ALIASES = {
    "dai tuong": "Đại tướng",
    "thuong tuong": "Thượng tướng",
    "trung tuong": "Trung tướng",
    "thieu tuong": "Thiếu tướng",
    "dai ta": "Đại tá",
    "thuong ta": "Thượng tá",
    "trung ta": "Trung tá",
    "thieu ta": "Thiếu tá",
    "dai uy": "Đại úy",
    "thuong uy": "Thượng úy",
    "trung uy": "Trung úy",
    "thieu uy": "Thiếu úy",
}


def _extract_rank(text: str) -> str | None:
    for rank in RANK_VALUES:
        if rank.casefold() in text.casefold():
            return rank
    folded = text.casefold()
    for alias, rank in RANK_ALIASES.items():
        if alias in folded:
            return rank
    return None


def _is_identifier_segment(segment: str) -> bool:
    return (
        _extract_citizen_id(segment) is not None
        or _extract_phone(segment) is not None
        or _extract_birth(segment) is not None
        or _extract_rank(segment) is not None
    )


def _first_extracted(segments: list[str], extractor: Any) -> str | None:
    for segment in segments:
        value = extractor(segment)
        if value is not None:
            return value
    return None


def _sheet1_cells_for_row(row_number: int, row: dict[str, Any]) -> list[dict[str, Any]]:
    return [
        {"column_letter": "A", "header": "STT", "is_required": True, "value": str(row_number)},
        {"column_letter": "B", "header": "Họ và tên*", "is_required": True, "value": row.get("full_name_raw")},
        {"column_letter": "C", "header": "CCCD", "is_required": False, "value": row.get("citizen_id_raw")},
        {"column_letter": "E", "header": "Năm sinh", "is_required": False, "value": row.get("legacy_birth_raw")},
        {"column_letter": "AF", "header": "Địa chỉ hiện nay", "is_required": False, "value": row.get("legacy_current_address_raw")},
        {"column_letter": "AS", "header": "Cấp bậc", "is_required": False, "value": row.get("legacy_rank_raw")},
        {"column_letter": "AU", "header": "Chức vụ", "is_required": False, "value": row.get("legacy_title_raw")},
        {"column_letter": "AW", "header": "Đơn vị trước khi nghỉ hưu", "is_required": False, "value": row.get("legacy_former_unit_raw")},
    ]


def _draft_row_from_line(line: dict[str, Any], page_number: int, row_number: int) -> dict[str, Any] | None:
    raw_segments = _split_segments(line["segments"])
    if not raw_segments:
        return None
    joined = _clean_text(" ".join(raw_segments))
    if _is_header_or_section(joined):
        return None

    segments = list(raw_segments)
    stt = row_number
    if segments and re.fullmatch(r"\d{1,3}", segments[0]):
        stt = int(segments.pop(0))

    name = next((segment for segment in segments if _looks_like_name(segment)), None)
    if name is None:
        before_identifier: list[str] = []
        for segment in segments:
            if _is_identifier_segment(segment):
                break
            before_identifier.append(segment)
        candidate = _clean_text(" ".join(before_identifier))
        name = candidate if _looks_like_name(candidate) else None
    if name is None:
        return None

    name_index = segments.index(name) if name in segments else -1
    after_name_segments = segments[name_index + 1 :] if name_index >= 0 else segments
    after_name_text = " ".join(after_name_segments)

    citizen_id = _first_extracted(after_name_segments, _extract_citizen_id) or _extract_citizen_id(after_name_text) or _extract_citizen_id(joined)
    phone = _first_extracted(after_name_segments, _extract_phone) or _extract_phone(after_name_text) or _extract_phone(joined)
    birth = _first_extracted(after_name_segments, _extract_birth) or _extract_birth(after_name_text) or _extract_birth(joined)
    rank = _first_extracted(after_name_segments, _extract_rank) or _extract_rank(after_name_text) or _extract_rank(joined)

    remaining = [
        segment
        for segment in segments
        if segment != name
        and segment != citizen_id
        and segment != phone
        and segment != birth
        and segment != rank
        and _extract_citizen_id(segment) is None
        and _extract_phone(segment) is None
        and _extract_birth(segment) is None
        and _extract_rank(segment) is None
    ]

    title = remaining[0] if len(remaining) > 0 else None
    former_unit = remaining[1] if len(remaining) > 1 else None
    current_address = " ".join(remaining[2:]) if len(remaining) > 2 else None
    if current_address is None:
        current_address = next((segment for segment in remaining if _contains_any(segment, ["phường", "xã", "quận", "huyện", "đường", "ấp", "khu phố"])), None)

    warnings = []
    if citizen_id is None:
        warnings.append("missing_citizen_id")
    confidence = line.get("confidence")
    if confidence is not None and confidence < 0.7:
        warnings.append("low_confidence_ocr")

    row = {
        "row_number_hint": row_number,
        "full_name_raw": name,
        "citizen_id_raw": citizen_id,
        "legacy_birth_raw": birth,
        "legacy_current_address_raw": current_address,
        "legacy_phone_raw": phone,
        "legacy_rank_raw": rank,
        "legacy_title_raw": title,
        "legacy_former_unit_raw": former_unit,
        "ocr_meta": {
            "page_number": page_number,
            "table_id": f"page-{page_number}",
            "bbox": line["bbox"],
            "confidence": confidence,
            "candidates": {"segments": raw_segments},
        },
        "warnings": warnings,
        "source_text": line["text"],
    }
    row["sheet1_cells"] = _sheet1_cells_for_row(stt, row)
    return row


def _try_native_pdf_response(request: dict[str, Any], source_kind: str) -> dict[str, Any] | None:
    if request["source_path"].suffix.lower() != ".pdf" or request["mode"] == "ocr":
        return None

    pages_text = _extract_native_pdf_text(request["source_path"], int(request["max_pages"]))
    if pages_text is None:
        if request["mode"] == "native_text":
            return _error_response(request["request_id"], ["native_text_not_available"], source_kind=source_kind)
        return None

    response_pages: list[dict[str, Any]] = []
    draft_rows: list[dict[str, Any]] = []
    for page_index, page_text in enumerate(pages_text, start=1):
        response_pages.append(
            {
                "page_number": page_index,
                "parse_mode": "native_text",
                "plain_text": page_text,
                "warnings": [],
            }
        )
        for raw_line in page_text.splitlines():
            clean_line = _clean_text(raw_line)
            if not clean_line:
                continue
            row = _draft_row_from_line(
                {
                    "segments": [clean_line],
                    "text": clean_line,
                    "bbox": [0, 0, 0, 0],
                    "confidence": None,
                },
                page_index,
                len(draft_rows) + 1,
            )
            if row is not None:
                draft_rows.append(row)
            if len(draft_rows) >= int(request["max_rows"]):
                break

    if not draft_rows and request["mode"] == "auto":
        return None
    warnings = [] if draft_rows else ["no_person_rows_detected"]
    return _ok_response(request["request_id"], source_kind, response_pages, draft_rows, warnings=warnings)


def _analyze_real_backend(request: dict[str, Any], source_kind: str) -> dict[str, Any]:
    native_pdf_response = _try_native_pdf_response(request, source_kind)
    if native_pdf_response is not None:
        return native_pdf_response

    doctor = backend_doctor()
    if doctor["errors"]:
        return _real_backend_missing_response(request["request_id"], source_kind)

    ragflow_root = _ragflow_deepdoc_root()
    model_dir = _ragflow_model_dir(ragflow_root)
    assert ragflow_root is not None
    assert model_dir is not None

    try:
        detector = _load_deepdoc_detector(ragflow_root, model_dir)
        predictor = _load_vietocr_predictor(bool(request["prefer_gpu"]))
        source_pages = _load_source_pages(request["source_path"], int(request["max_pages"]))
        response_pages: list[dict[str, Any]] = []
        draft_rows: list[dict[str, Any]] = []

        for page_index, image in enumerate(source_pages[: int(request["max_pages"])], start=1):
            items = _detect_and_recognize_page(image, detector, predictor, page_index)
            lines = _group_items_into_lines(items)
            response_pages.append(
                {
                    "page_number": page_index,
                    "parse_mode": "ocr",
                    "plain_text": "\n".join(line["text"] for line in lines),
                    "warnings": [] if lines else ["no_text_detected"],
                }
            )
            for line in lines:
                row = _draft_row_from_line(line, page_index, len(draft_rows) + 1)
                if row is not None:
                    draft_rows.append(row)
                if len(draft_rows) >= int(request["max_rows"]):
                    break
            if len(draft_rows) >= int(request["max_rows"]):
                break

        warnings = [] if draft_rows else ["no_person_rows_detected"]
        return _ok_response(request["request_id"], source_kind, response_pages, draft_rows, warnings=warnings)
    except Exception as exc:
        return _error_response(
            request["request_id"],
            [f"real_backend_failed:{type(exc).__name__}:{_clean_text(exc)}"],
            warnings=["manifest-backed synthetic fixtures work"],
            source_kind=source_kind,
        )


def _respond(raw_request: dict[str, Any]) -> dict[str, Any]:
    request, errors = _normalize_request(raw_request)
    if request is None:
        request_id = raw_request.get("request_id") if isinstance(raw_request.get("request_id"), str) else ""
        return _error_response(request_id or "", errors)

    source_path = request["source_path"]
    assert isinstance(source_path, Path)
    if not source_path.exists():
        return _error_response(request["request_id"], ["source_path_not_found"], source_kind=_source_kind_for_extension(source_path.suffix.lower()))

    extension = source_path.suffix.lower()
    if extension not in SUPPORTED_EXTENSIONS:
        return _error_response(request["request_id"], ["unsupported_source_type"], source_kind=_source_kind_for_extension(extension))

    fixture = _select_fixture_payload(source_path)
    if fixture is None:
        return _analyze_real_backend(request, _source_kind_for_extension(extension))

    source_kind = fixture.get("source_kind") or _source_kind_for_extension(extension)
    pages = fixture.get("pages", [])
    draft_rows = fixture.get("draft_rows", [])
    warnings = list(fixture.get("warnings", []))
    errors = list(fixture.get("errors", []))

    page_limit = request["max_pages"]
    row_limit = request["max_rows"]
    assert isinstance(page_limit, int)
    assert isinstance(row_limit, int)

    pages = pages[:page_limit]
    draft_rows = draft_rows[:row_limit]

    if errors:
        return _error_response(request["request_id"], errors, warnings=warnings, source_kind=source_kind)

    response = _ok_response(
        request["request_id"],
        source_kind,
        pages,
        draft_rows,
        warnings=warnings,
    )
    if request["emit_debug_artifacts"]:
        response["debug"] = {
            "manifest_path": str(_manifest_path(source_path)),
        }
    return response


def _render_fixture_image(target_path: Path, title: str, rows: list[dict[str, Any]]) -> None:
    if Image is None or ImageDraw is None:
        raise RuntimeError("pillow_not_available")

    canvas = Image.new("RGB", (3000, 1800), "white")
    draw = ImageDraw.Draw(canvas)
    font = _load_fixture_font(38)
    header_font = _load_fixture_font(52)

    draw.rectangle([48, 48, 2952, 1752], outline="black", width=3)
    draw.text((72, 72), title, fill="black", font=header_font)
    draw.text((72, 150), "STT | Ho va ten | CCCD | Nam sinh | Cap bac | Chuc vu | Don vi truoc nghi huu | Dia chi | SDT", fill="black", font=font)
    y = 240
    for row in rows:
        line = " | ".join(
            [
                row["sheet1_cells"][0]["value"] or "",
                row["full_name_raw"] or "",
                row["citizen_id_raw"] or "",
                row["legacy_birth_raw"] or "",
                row["legacy_rank_raw"] or "",
                row["legacy_title_raw"] or "",
                row["legacy_former_unit_raw"] or "",
                row["legacy_current_address_raw"] or "",
                row["legacy_phone_raw"] or "",
            ]
        )
        draw.text((72, y), line, fill="black", font=font)
        y += 90

    if target_path.suffix.lower() == ".pdf":
        canvas.save(target_path, "PDF")
    elif target_path.suffix.lower() in {".jpg", ".jpeg"}:
        canvas.save(target_path, quality=95)
    else:
        canvas.save(target_path)


def _load_fixture_font(size: int) -> Any:
    if ImageFont is None:
        return None
    for path in (
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf",
    ):
        if Path(path).exists():
            return ImageFont.truetype(path, size=size)
    return ImageFont.load_default()


def _fixture_manifest(source_kind: str) -> dict[str, Any]:
    return {
        "source_kind": source_kind,
        "pages": DEMO_PAGES,
        "draft_rows": DEMO_ROWS,
        "warnings": [],
        "errors": [],
    }


def generate_fixtures(out_dir: Path) -> list[Path]:
    if Image is None or ImageDraw is None:
        raise RuntimeError("pillow_not_available")

    out_dir.mkdir(parents=True, exist_ok=True)
    created: list[Path] = []
    for extension in (".pdf", ".png", ".jpg"):
        source_path = out_dir / f"qndb-ocr-demo{extension}"
        _render_fixture_image(source_path, f"Local OCR demo {extension[1:].upper()}", DEMO_ROWS)
        _dump_json(_manifest_path(source_path), _fixture_manifest(_source_kind_for_extension(extension)))
        created.append(source_path)
    return created


def smoke() -> int:
    with tempfile.TemporaryDirectory(prefix="ocr-sidecar-smoke-") as tmp:
        out_dir = Path(tmp)
        files = generate_fixtures(out_dir)
        for source_path in files:
            request = {
                "request_id": f"smoke-{source_path.suffix.lower().lstrip('.')}",
                "source_path": str(source_path.resolve()),
                "mode": "auto",
                "max_pages": 20,
                "max_rows": 200,
                "lang": "vi",
                "prefer_gpu": False,
                "emit_debug_artifacts": False,
            }
            request_path = out_dir / f"{source_path.name}.request.json"
            _dump_json(request_path, request)
            completed = subprocess.run(
                [sys.executable, str(Path(__file__).resolve()), "run", "--request-file", str(request_path)],
                check=True,
                capture_output=True,
                text=True,
            )
            response = json.loads(completed.stdout)
            assert response["status"] == "ok", response
            assert response["request_id"] == request["request_id"], response
            assert response["draft_rows"], response
            assert response["draft_rows"][0]["full_name_raw"] == "Nguyen Van A", response
            assert response["draft_rows"][1]["citizen_id_raw"] == "079123456789", response
            print(f"smoke ok: {source_path.name} -> {len(response['draft_rows'])} rows")
        return 0


def _build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="Local OCR sidecar boundary for synthetic fixtures.")
    subparsers = parser.add_subparsers(dest="command")

    run_parser = subparsers.add_parser("run", help="Read a request JSON payload and emit response JSON.")
    run_parser.add_argument("--request-file", type=Path, help="Read the request JSON from a file instead of stdin.")
    run_parser.add_argument("--request-json", help="Read the request JSON from a command-line string.")

    generate_parser = subparsers.add_parser("generate-fixtures", help="Create deterministic PNG/JPG/PDF demo fixtures.")
    generate_parser.add_argument("--out", type=Path, required=True, help="Output directory for generated demo files.")

    subparsers.add_parser("smoke", help="Generate demo fixtures and assert the local boundary works.")
    subparsers.add_parser("doctor", help="Report local OCR backend readiness.")
    return parser


def _run_command(args: argparse.Namespace) -> int:
    if args.request_json is not None:
        raw_request = json.loads(args.request_json)
    elif args.request_file is not None:
        raw_request = _load_json(args.request_file)
    else:
        raw_request = _read_request(sys.stdin)

    response = _respond(raw_request)
    json.dump(response, sys.stdout, ensure_ascii=False, indent=2)
    sys.stdout.write("\n")
    return 0


def _generate_command(args: argparse.Namespace) -> int:
    created = generate_fixtures(args.out)
    for path in created:
        print(path)
        print(_manifest_path(path))
    return 0


def main(argv: list[str] | None = None) -> int:
    argv = list(sys.argv[1:] if argv is None else argv)
    if not argv or argv[0] not in {"run", "generate-fixtures", "smoke", "doctor", "-h", "--help"}:
        argv = ["run", *argv]

    parser = _build_parser()
    args = parser.parse_args(argv)

    if args.command == "generate-fixtures":
        return _generate_command(args)
    if args.command == "smoke":
        return smoke()
    if args.command == "doctor":
        json.dump(backend_doctor(), sys.stdout, ensure_ascii=False, indent=2)
        sys.stdout.write("\n")
        return 0
    return _run_command(args)


if __name__ == "__main__":
    raise SystemExit(main())
