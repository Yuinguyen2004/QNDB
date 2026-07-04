#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
VENV_DIR="${QNDB_OCR_VENV:-"$ROOT_DIR/.ocr-venv"}"
DOWNLOAD_MODELS=0

for arg in "$@"; do
  case "$arg" in
    --download-models)
      DOWNLOAD_MODELS=1
      ;;
    *)
      echo "Unknown argument: $arg" >&2
      echo "Usage: $0 [--download-models]" >&2
      exit 2
      ;;
  esac
done

python3 -m venv "$VENV_DIR"
"$VENV_DIR/bin/python" -m pip install --upgrade pip
"$VENV_DIR/bin/pip" install "setuptools>=78.1.1,<81.0.0"
"$VENV_DIR/bin/pip" install torch torchvision --index-url https://download.pytorch.org/whl/cpu
"$VENV_DIR/bin/pip" install \
  "vietocr==0.3.13" \
  "onnxruntime==1.23.2" \
  "opencv-python-headless>=4.10.0" \
  "pyclipper>=1.4.0,<2.0.0" \
  "pdfplumber==0.10.4" \
  "huggingface_hub>=0.24.0" \
  "chardet>=5.2.0,<6.0.0"

if [[ "$DOWNLOAD_MODELS" == "1" ]]; then
  QNDB_ROOT_DIR="$ROOT_DIR" "$VENV_DIR/bin/python" <<'PY'
from pathlib import Path
import os
import urllib.request

from huggingface_hub import snapshot_download
from vietocr.tool.config import Cfg

root = Path(os.environ["QNDB_ROOT_DIR"])
vietocr_dir = root / ".ocr-backends" / "vietocr"
vietocr_dir.mkdir(parents=True, exist_ok=True)
config_path = vietocr_dir / "config.yml"
weights_path = vietocr_dir / "vgg_transformer.pth"

config = Cfg.load_config_from_name("vgg_transformer")
weights_url = config["weights"]
if not weights_path.exists():
    urllib.request.urlretrieve(weights_url, weights_path)
config["weights"] = str(weights_path)
config["device"] = "cpu"
config["quiet"] = True
if isinstance(config.get("cnn"), dict):
    config["cnn"]["pretrained"] = False
config.save(config_path)

ragflow_root = Path(os.environ.get("RAGFLOW_DEEPDOC_ROOT", root / ".ocr-backends" / "ragflow"))
model_dir = Path(os.environ.get("RAGFLOW_DEEPDOC_MODEL_DIR", ragflow_root / "rag" / "res" / "deepdoc"))
model_dir.mkdir(parents=True, exist_ok=True)
snapshot_download(repo_id="InfiniFlow/deepdoc", local_dir=str(model_dir))

print(f"VietOCR config: {config_path}")
print(f"VietOCR weights: {weights_path}")
print(f"DeepDoc models: {model_dir}")
PY
fi

cat <<EOF
VietOCR venv ready:
  $VENV_DIR

Before running real RAGFlow DeepDoc OCR, set:
  export RAGFLOW_DEEPDOC_ROOT=/path/to/ragflow
  export PYTHONPATH="\$RAGFLOW_DEEPDOC_ROOT:\$PYTHONPATH"
  export VIETOCR_CONFIG_PATH="$ROOT_DIR/.ocr-backends/vietocr/config.yml"
  export VIETOCR_WEIGHTS_PATH="$ROOT_DIR/.ocr-backends/vietocr/vgg_transformer.pth"

Then check:
  "$VENV_DIR/bin/python" tools/ocr-sidecar/ocr_sidecar.py doctor

This script intentionally does not install the PyPI package named deepdoc; it is
not the RAGFlow DeepDoc OCR/layout parser.

Use --download-models once on a connected setup machine to cache VietOCR and
DeepDoc model files locally before OCR runtime.
EOF
