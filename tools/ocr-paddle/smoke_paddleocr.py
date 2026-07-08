from __future__ import annotations

import json
import os
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
RUN_DIR = ROOT / "tools" / "ocr-paddle" / "runs" / "smoke"
IMAGE_PATH = RUN_DIR / "vietnamese_sample.png"
MODEL_NAME = os.environ.get("OCR_PADDLE_MODEL", "latin_PP-OCRv5_mobile_rec")
INPUT_WIDTH = int(os.environ.get("OCR_PADDLE_INPUT_WIDTH", "960"))

os.environ.setdefault("PADDLE_PDX_CACHE_HOME", str(ROOT / "tools" / "ocr-paddle" / "models"))
os.environ.setdefault("PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK", "True")

from paddleocr import TextRecognition  # noqa: E402


def make_sample_image() -> None:
    RUN_DIR.mkdir(parents=True, exist_ok=True)
    image = Image.new("RGB", (900, 180), "white")
    draw = ImageDraw.Draw(image)
    font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 46)
    draw.text((28, 50), "Nguyen Van An 012345678901", fill="black", font=font)
    image.save(IMAGE_PATH)


def main() -> None:
    make_sample_image()

    recognizer = TextRecognition(
        model_name=MODEL_NAME,
        input_shape=(3, 48, INPUT_WIDTH),
    )
    try:
        result = recognizer.predict(str(IMAGE_PATH))
    finally:
        recognizer.close()

    payload = [item.json if hasattr(item, "json") else item for item in result]
    text = json.dumps(payload, ensure_ascii=False)

    assert "Nguyen" in text, text
    assert "012345678901" in text.replace(" ", ""), text
    print(f"OK {MODEL_NAME} recognized name sample and 12 digits at width {INPUT_WIDTH}.")


if __name__ == "__main__":
    main()
