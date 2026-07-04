# Local OCR Sidecar

This sidecar is local-only. It reads one JSON request from stdin or `--request-file`
and writes one JSON response to stdout.

## Commands

```bash
python3 tools/ocr-sidecar/ocr_sidecar.py doctor
python3 tools/ocr-sidecar/ocr_sidecar.py smoke
python3 tools/ocr-sidecar/ocr_sidecar.py generate-fixtures --out /tmp/qndb-ocr-demo
```

`smoke` proves the app boundary with deterministic synthetic PDF, PNG, and JPG
fixtures. It does not prove real OCR model quality.

## Real Backend

The target backend is VietOCR plus RAGFlow DeepDoc run locally. Do not use the
unrelated `deepdoc` package from PyPI for OCR/layout; it is not the RAGFlow
document parser.

Create the local VietOCR environment:

```bash
tools/ocr-sidecar/setup_backend.sh
```

Cache VietOCR and DeepDoc model files for this machine:

```bash
RAGFLOW_DEEPDOC_ROOT="$PWD/.ocr-backends/ragflow" \
  tools/ocr-sidecar/setup_backend.sh --download-models
```

The sidecar currently checks:

- `vietocr` Python module is importable.
- `RAGFLOW_DEEPDOC_ROOT` points to a local RAGFlow checkout/folder.
- `VIETOCR_CONFIG_PATH` and `VIETOCR_WEIGHTS_PATH` point to local files, or
  the default `.ocr-backends/vietocr/config.yml` and
  `.ocr-backends/vietocr/vgg_transformer.pth` exist.
- RAGFlow DeepDoc ONNX files exist under
  `$RAGFLOW_DEEPDOC_ROOT/rag/res/deepdoc` or `RAGFLOW_DEEPDOC_MODEL_DIR`.
- The checkout contains `deepdoc/vision/t_ocr.py`,
  `deepdoc/vision/t_recognizer.py`, and `deepdoc/parser`.
- DeepDoc OCR can be imported directly without installing the unrelated PyPI
  `deepdoc` package.
- Poppler tools are available for PDF handling.

Example setup check:

```bash
export RAGFLOW_DEEPDOC_ROOT=/path/to/ragflow
export PYTHONPATH="$RAGFLOW_DEEPDOC_ROOT:$PYTHONPATH"
export VIETOCR_CONFIG_PATH="$PWD/.ocr-backends/vietocr/config.yml"
export VIETOCR_WEIGHTS_PATH="$PWD/.ocr-backends/vietocr/vgg_transformer.pth"
.ocr-venv/bin/python tools/ocr-sidecar/ocr_sidecar.py doctor
```

Until those are present, non-manifest files return a clear setup error and no
draft batch is created by the app.

The runtime OCR path does not call cloud OCR. Model downloads are a setup step;
for customer machines, preseed `.ocr-backends/vietocr` and
`rag/res/deepdoc` before demo/runtime use.
