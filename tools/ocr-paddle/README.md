# Lightweight OCR Lab

Local lab for the next OCR attempt. This stays outside the product app until
quality and laptop performance are proven.

## Setup

```bash
tools/ocr-paddle/setup.sh
```

The setup creates `.ocr-paddle-venv`, installs PaddleOCR CPU dependencies,
downloads `latin_PP-OCRv5_mobile_rec` into `tools/ocr-paddle/models/`, and runs
a recognition-only smoke image.

## Dataset Shape

When the customer PDFs arrive, convert them to cropped field images and label
files:

```text
relative/path/to/crop.png<TAB>expected text
```

Keep raw customer data under `tools/ocr-paddle/data/`; it is ignored by git.

## Scope

- Baseline: PaddleOCR PP-OCRv5 mobile recognition.
- First target: Vietnamese Latin text and numeric fields.
- Long fields use wider recognition input (`3x48x960`) to avoid over-compressing
  names plus CCCD numbers.
- Skip app integration until OCR reaches acceptable review metrics.
- Skip full-page VLM OCR for customer laptops.
