#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT_DIR="$ROOT_DIR/dist/qndb-showcase"

rm -rf "$OUT_DIR"
dotnet publish "$ROOT_DIR/src/ReserveForce.App/ReserveForce.App.csproj" \
  -c Release \
  -o "$OUT_DIR" \
  --nologo
dotnet publish "$ROOT_DIR/src/ReserveForce.Cli/ReserveForce.Cli.csproj" \
  -c Release \
  -o "$OUT_DIR" \
  --nologo

cat > "$OUT_DIR/README-demo.txt" <<'TXT'
Quản lý Quân nhân Dự bị - MVP demo

1. Chạy ReserveForce.App.
2. Chọn tệp Excel template chính thức.
3. Chọn nơi lưu database SQLite.
4. Bấm "Nhập template".
5. Xem tổng quan, lỗi/cảnh báo, backup gần đây và trạng thái toàn vẹn.
6. Bấm "Tạo backup" để tạo backup thủ công.
7. Chọn một backup, chờ kiểm tra restore, tích ô xác nhận rồi bấm "Phục hồi backup" nếu cần diễn thử restore.

Smoke CLI:
  dotnet ReserveForce.Cli.dll backup --database data/qndb-showcase.db
  dotnet ReserveForce.Cli.dll backups --database data/qndb-showcase.db
  dotnet ReserveForce.Cli.dll restore --database data/qndb-showcase.db --backup-id <id> --confirm

Dòng backups hợp lệ sẽ kết thúc bằng OK. HASH_MISMATCH nghĩa là file backup không còn khớp mã kiểm tra đã lưu.

Lưu ý: màn hình demo chỉ hiển thị số liệu tổng hợp, không hiển thị dữ liệu cá nhân từng dòng.
TXT

echo "Demo package: $OUT_DIR"
