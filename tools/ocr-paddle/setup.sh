#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
VENV="${OCR_PADDLE_VENV:-"$ROOT/.ocr-paddle-venv"}"
PIP_TIMEOUT="${PIP_TIMEOUT:-120}"
export PADDLE_PDX_CACHE_HOME="${PADDLE_PDX_CACHE_HOME:-"$ROOT/tools/ocr-paddle/models"}"
export PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK="${PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK:-True}"

python3 -m venv "$VENV"
"$VENV/bin/python" -m pip install --disable-pip-version-check --timeout "$PIP_TIMEOUT" --upgrade pip
"$VENV/bin/python" -m pip install --disable-pip-version-check --timeout "$PIP_TIMEOUT" --retries 5 -r "$ROOT/tools/ocr-paddle/requirements.txt"
"$VENV/bin/python" "$ROOT/tools/ocr-paddle/smoke_paddleocr.py"
