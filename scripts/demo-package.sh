#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT_DIR="$ROOT_DIR/dist/qndb-showcase"

rm -rf "$OUT_DIR"
dotnet publish "$ROOT_DIR/src/ReserveForce.App/ReserveForce.App.csproj" \
  -c Release \
  -o "$OUT_DIR" \
  --nologo

cat > "$OUT_DIR/README-demo.txt" <<'TXT'
Quản lý Quân nhân Dự bị - MVP demo

1. Chạy ReserveForce.App.
2. Chọn tệp Excel template chính thức.
3. Chọn nơi lưu database SQLite.
4. Bấm "Nhập template".
5. Xem tổng quan, lỗi/cảnh báo và backup gần đây.

Lưu ý: màn hình demo chỉ hiển thị số liệu tổng hợp, không hiển thị dữ liệu cá nhân từng dòng.
TXT

echo "Demo package: $OUT_DIR"
