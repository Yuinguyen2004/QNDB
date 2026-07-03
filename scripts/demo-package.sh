#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
RUNTIME="${RUNTIME:-win-x64}"
SELF_CONTAINED="${SELF_CONTAINED:-true}"
OUT_DIR="$ROOT_DIR/dist/qndb-pilot-$RUNTIME"
BUILD_TIME="$(date -u +"%Y-%m-%dT%H:%M:%SZ")"
FAKE_WORKBOOK="$ROOT_DIR/data/training/qndb-pilot-fake.xlsx"
OFFICIAL_TEMPLATE="$ROOT_DIR/QNDB_đợt_2_final.xlsx"

rm -rf "$OUT_DIR"
dotnet publish "$ROOT_DIR/src/ReserveForce.App/ReserveForce.App.csproj" \
  -c Release \
  -r "$RUNTIME" \
  --self-contained "$SELF_CONTAINED" \
  -o "$OUT_DIR" \
  --nologo
dotnet publish "$ROOT_DIR/src/ReserveForce.Cli/ReserveForce.Cli.csproj" \
  -c Release \
  -r "$RUNTIME" \
  --self-contained "$SELF_CONTAINED" \
  -o "$OUT_DIR" \
  --nologo

mkdir -p "$OUT_DIR/training" "$OUT_DIR/data"
if [[ ! -f "$FAKE_WORKBOOK" && -f "$OFFICIAL_TEMPLATE" ]]; then
  mkdir -p "$(dirname "$FAKE_WORKBOOK")"
  dotnet run --project "$ROOT_DIR/src/ReserveForce.Cli/ReserveForce.Cli.csproj" -- \
    fake-workbook --template "$OFFICIAL_TEMPLATE" --output "$FAKE_WORKBOOK"
fi
if [[ -f "$FAKE_WORKBOOK" ]]; then
  cp "$FAKE_WORKBOOK" "$OUT_DIR/training/qndb-pilot-fake.xlsx"
fi

cat > "$OUT_DIR/README-pilot.txt" <<'TXT'
Quản lý Quân nhân Dự bị - Gói pilot Windows

Mục đích:
- Chạy thử app desktop local trên Windows cho một người dùng.
- Dùng workbook fake trong thư mục training để tập huấn và smoke test.
- Không dùng workbook dữ liệu thật trong gói pilot.

Yêu cầu:
- Windows x64.
- Không cần cài .NET riêng khi manifest ghi Self-contained: true.
- Nếu tự build với SELF_CONTAINED=false thì máy Windows cần .NET Desktop Runtime 8.

Chạy UI:
1. Mở ReserveForce.App.exe.
2. Chọn database trong thư mục data, ví dụ data\qndb-pilot.db.
3. Nhập passphrase do người dùng đặt. Cần nhập lại passphrase này ở mỗi lần mở database.
4. Nếu nhập template chính thức, chọn training\qndb-pilot-fake.xlsx ở ô "File nhập template", bấm "Rà soát", rồi bấm "Commit template" khi muốn ghi dữ liệu.
5. Nếu nhập Excel khác mẫu, chọn workbook ở ô "File khác mẫu", bấm dò cột, rà lại mapping/dòng nháp, rồi bấm "Commit khác mẫu" khi muốn ghi dữ liệu.
6. Khi xuất dữ liệu, chọn workbook chính thức ở ô "Template xuất" và chọn nơi lưu bản xuất ở ô "File xuất".
7. Dùng tìm kiếm, sửa hồ sơ, ẩn/khôi phục, backup, restore, export theo nhu cầu pilot.

Smoke CLI trong PowerShell:
  Các lệnh này dùng passphrase placeholder cho smoke/dev. Với dữ liệu thật, ưu tiên app desktop và không ghi passphrase thật vào lịch sử shell/log dùng chung.
  .\ReserveForce.Cli.exe import --workbook training\qndb-pilot-fake.xlsx --database data\qndb-pilot.db --passphrase <passphrase> --review-only
  .\ReserveForce.Cli.exe people --database data\qndb-pilot.db --passphrase <passphrase> --limit 1
  .\ReserveForce.Cli.exe backup --database data\qndb-pilot.db --passphrase <passphrase>
  .\ReserveForce.Cli.exe backups --database data\qndb-pilot.db --passphrase <passphrase>

Kỳ vọng bảo mật:
- Không hiển thị CCCD đầy đủ trong danh sách hoặc smoke output.
- Không lưu passphrase thật trong README, manifest, hoặc output smoke.
- Backup hợp lệ hiển thị OK; HASH_MISMATCH nghĩa là file backup đã bị đổi.

Ghi chú:
- Workbook fake cố ý có dòng thiếu CCCD, CCCD sai, CCCD trùng, thiếu họ tên, sai danh mục và xung đột để tập quy trình rà soát.
- Database và backup nằm local trong thư mục data nếu dùng các lệnh mẫu trên.
TXT

cat > "$OUT_DIR/manifest.txt" <<TXT
QNDB Management Windows pilot package
Build time UTC: $BUILD_TIME
Runtime: $RUNTIME
Self-contained: $SELF_CONTAINED

Artifacts:
- ReserveForce.App.exe
- ReserveForce.Cli.exe
- ReserveForce.Cli.dll
- README-pilot.txt
- training/qndb-pilot-fake.xlsx

Smoke commands:
- Use the placeholder passphrase only for package smoke/dev checks. Do not put a real unit passphrase in shared shell history or logs.
- .\\ReserveForce.Cli.exe import --workbook training\\qndb-pilot-fake.xlsx --database data\\qndb-pilot.db --passphrase <passphrase> --review-only
- .\\ReserveForce.Cli.exe people --database data\\qndb-pilot.db --passphrase <passphrase> --limit 1
- .\\ReserveForce.Cli.exe backup --database data\\qndb-pilot.db --passphrase <passphrase>
- .\\ReserveForce.Cli.exe backups --database data\\qndb-pilot.db --passphrase <passphrase>

Expected personnel privacy token:
- ****

Expected review-only token:
- Chưa commit dữ liệu

Expected backup integrity token:
- OK
TXT

echo "Pilot package: $OUT_DIR"
