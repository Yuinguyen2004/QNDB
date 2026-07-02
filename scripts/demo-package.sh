#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT_DIR="$ROOT_DIR/dist/qndb-showcase"
BUILD_TIME="$(date -u +"%Y-%m-%dT%H:%M:%SZ")"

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
5. Xem tổng quan, lỗi/cảnh báo, danh sách quân nhân, chi tiết hồ sơ đã chọn và tìm kiếm theo họ tên hoặc 4 số cuối CCCD.
6. Xem backup gần đây và trạng thái toàn vẹn.
7. Bấm "Tạo backup" để tạo backup thủ công.
8. Chọn một backup, chờ kiểm tra restore, tích ô xác nhận rồi bấm "Phục hồi backup" nếu cần diễn thử restore.

Smoke CLI:
  dotnet ReserveForce.Cli.dll import --workbook <file.xlsx> --database data/qndb-showcase.db
  dotnet ReserveForce.Cli.dll people --database data/qndb-showcase.db
  dotnet ReserveForce.Cli.dll people --database data/qndb-showcase.db --limit 1
  dotnet ReserveForce.Cli.dll people --database data/qndb-showcase.db --search missing
  dotnet ReserveForce.Cli.dll backup --database data/qndb-showcase.db
  dotnet ReserveForce.Cli.dll backups --database data/qndb-showcase.db
  dotnet ReserveForce.Cli.dll restore --database data/qndb-showcase.db --backup-id <id> --confirm

Dòng people chỉ hiển thị họ tên, CCCD đã che và ngày tạo.
Thêm --limit <1-50> để giảm số dòng xem trước; mặc định là 50.
Khi không có hồ sơ phù hợp, people sẽ in "Không có hồ sơ phù hợp.".
Dòng backups hợp lệ sẽ kết thúc bằng OK. HASH_MISMATCH nghĩa là file backup không còn khớp mã kiểm tra đã lưu.

Lưu ý: CCCD đầy đủ không được hiển thị trong UI hoặc CLI demo.
TXT

cat > "$OUT_DIR/manifest.txt" <<TXT
QNDB Management MVP demo package
Build time UTC: $BUILD_TIME

Artifacts:
- ReserveForce.App
- ReserveForce.Cli.dll
- README-demo.txt

Smoke commands:
- dotnet ReserveForce.Cli.dll import --workbook <file.xlsx> --database data/qndb-showcase.db
- dotnet ReserveForce.Cli.dll people --database data/qndb-showcase.db
- dotnet ReserveForce.Cli.dll people --database data/qndb-showcase.db --limit 1
- dotnet ReserveForce.Cli.dll people --database data/qndb-showcase.db --search missing
- dotnet ReserveForce.Cli.dll backup --database data/qndb-showcase.db
- dotnet ReserveForce.Cli.dll backups --database data/qndb-showcase.db
- dotnet ReserveForce.Cli.dll restore --database data/qndb-showcase.db --backup-id <id> --confirm

Expected personnel privacy token:
- ****

Expected empty personnel token:
- Không có hồ sơ phù hợp.

Expected backup integrity token:
- OK
TXT

echo "Demo package: $OUT_DIR"
