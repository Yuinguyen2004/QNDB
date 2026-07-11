#!/usr/bin/env python3
"""Private local OCR review cohort tooling; terminal output is aggregate-only."""
from __future__ import annotations

import argparse
import csv
import hashlib
import hmac
import os
import re
import subprocess
import tempfile
import unicodedata
from collections import defaultdict
from datetime import date, datetime
from pathlib import Path

from openpyxl import Workbook, load_workbook
from openpyxl.worksheet.datavalidation import DataValidation

SCHEMA = "ocr-review-v3"
FIELDS = ("citizen_id", "birth_date", "full_name")
PARTITIONS = ("train", "dev", "holdout")
STATUS = ("CHƯA DUYỆT", "ĐÃ XÁC NHẬN", "TỪ CHỐI", "KHÔNG ÁP DỤNG")
HEADERS = ("Mã ca", "STT", "Trường", "Ứng viên OCR", "Điểm OCR", "Nhãn tham chiếu", "Nhãn đã duyệt", "Trạng thái chính", "Người duyệt chính", "Duyệt chính UTC", "Trạng thái phụ", "Người duyệt phụ", "Duyệt phụ UTC", "Phân vùng")
CANDIDATE_FIELDS = ("case_id", "source_hash", "stt", "field", "candidate", "score", "reference_label", "train_only")
SPLIT_FIELDS = ("case_id", "source_hash", "stt", "partition", "candidate_digest", "seed_digest")
EXPECTED_TRAIN_ONLY_GROUPS = 16
HEX64 = re.compile(r"[0-9a-f]{64}")


def fail(message: str) -> None: raise ValueError(message)


def text(value: object) -> str:
    if isinstance(value, (date, datetime)): return value.strftime("%d/%m/%Y")
    return "" if value is None else str(value).strip()


def stt_text(value: object) -> str: return " ".join(text(value).split())


def safe_text(value: object) -> str:
    value = text(value)
    return "\u200b" + value if value and value[:1] in "=+-@" else value


def plain_text(value: str) -> str: return value[1:] if value.startswith("\u200b") else value


def digest_rows(rows: list[dict[str, str]], fields: tuple[str, ...]) -> str:
    digest = hashlib.sha256()
    for row in rows:
        digest.update("\x1f".join(row.get(field, "") for field in fields).encode()); digest.update(b"\n")
    return digest.hexdigest()


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1024 * 1024), b""): digest.update(chunk)
    return digest.hexdigest()


def read_csv(path: Path, required: tuple[str, ...]) -> list[dict[str, str]]:
    try:
        with path.open(encoding="utf-8", newline="") as handle:
            reader = csv.DictReader(handle)
            if not reader.fieldnames or not set(required).issubset(reader.fieldnames): fail("invalid CSV schema")
            return [{key: value or "" for key, value in row.items()} for row in reader]
    except OSError as exc: raise ValueError("unable to read local CSV") from exc


def repo_root() -> Path | None:
    try: return Path(subprocess.run(["git", "-C", str(Path(__file__).resolve().parent), "rev-parse", "--show-toplevel"], capture_output=True, text=True, check=True).stdout.strip()).resolve()
    except (OSError, subprocess.CalledProcessError): return None


def local_root(path: Path) -> Path:
    root = path.resolve(); root.mkdir(parents=True, exist_ok=True)
    repo = repo_root()
    if repo and root.is_relative_to(repo):
        if subprocess.run(["git", "check-ignore", "-q", "--", str(root)], cwd=repo).returncode != 0: fail("local root inside repository must be ignored")
    os.chmod(root, 0o700)
    return root


def existing_local_path(root: Path, path: Path, directory: bool = False) -> Path:
    lexical = Path(os.path.abspath(path))
    try: resolved = path.resolve(strict=True)
    except OSError as exc: raise ValueError("required local input is missing") from exc
    if lexical != resolved or not resolved.is_relative_to(root) or (directory and not resolved.is_dir()) or (not directory and not resolved.is_file()): fail("invalid local input path")
    return resolved


def official_input(path: Path) -> Path:
    try: resolved = path.resolve(strict=True)
    except OSError as exc: raise ValueError("official workbook is missing") from exc
    if not resolved.is_file() or Path(os.path.abspath(path)) != resolved: fail("invalid official workbook path")
    repo = repo_root()
    if repo and resolved.is_relative_to(repo) and subprocess.run(["git", "check-ignore", "-q", "--", str(resolved)], cwd=repo).returncode != 0: fail("official workbook inside repository must be ignored")
    return resolved


def local_path(root: Path, path: Path) -> Path:
    path = path.resolve()
    if not path.is_relative_to(root): fail("output path escapes local root")
    if path.exists(): fail("refusing to overwrite output")
    return path


def atomic_bytes(path: Path, payload: bytes) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    fd, temporary = tempfile.mkstemp(prefix=".ocr-", dir=path.parent)
    try:
        with os.fdopen(fd, "wb") as handle: handle.write(payload); handle.flush(); os.fsync(handle.fileno())
        os.chmod(temporary, 0o600); os.link(temporary, path)
    except FileExistsError as exc: raise ValueError("refusing to overwrite output") from exc
    finally: Path(temporary).unlink(missing_ok=True)


def write_csv(root: Path, path: Path, fields: tuple[str, ...], rows: list[dict[str, str]]) -> None:
    path = local_path(root, path)
    with tempfile.TemporaryDirectory(dir=root) as temporary:
        staged = Path(temporary) / "rows.csv"
        with staged.open("w", encoding="utf-8", newline="") as handle:
            writer = csv.DictWriter(handle, fieldnames=fields, extrasaction="ignore"); writer.writeheader(); writer.writerows(rows)
        atomic_bytes(path, staged.read_bytes())


def resolve_inside(root: Path, relative: str) -> Path:
    root, path = root.resolve(), (root / relative).resolve()
    if not path.is_relative_to(root): fail("source path escapes source root")
    return path


def source_hashes(path: Path, source_root: Path) -> dict[str, str]:
    result = {}
    for row in read_csv(path, ("doc_id", "source_path")):
        doc_id = row["doc_id"].strip()
        if not doc_id or doc_id in result: fail("invalid or duplicate source document id")
        source = resolve_inside(source_root, row["source_path"])
        if not source.is_file(): fail("indexed source file is missing")
        result[doc_id] = sha256_file(source)
    return result


def stt_map(path: Path) -> dict[tuple[str, str, str], tuple[str, str]]:
    result: dict[tuple[str, str, str], tuple[str, str]] = {}
    for row in read_csv(path, ("doc_id", "page", "side", "stt", "disposition")):
        key, stt, disposition = (row["doc_id"].strip(), row["page"].strip(), row["side"].strip()), stt_text(row["stt"]), row["disposition"].strip()
        if not all(key) or key in result or disposition not in {"INCLUDE", "EXCLUDE_LAYOUT"} or (disposition == "INCLUDE" and not stt): fail("invalid reviewed STT mapping")
        result[key] = (stt, disposition)
    return result


def official_rows(path: Path) -> dict[str, dict[str, str]]:
    path = official_input(path); before = sha256_file(path); book = None
    try:
        book = load_workbook(path, read_only=True, data_only=True)
        if "1.Thông tin chung" not in book.sheetnames: fail("official workbook sheet is missing")
        result = {}
        for values in book["1.Thông tin chung"].iter_rows(min_row=8, max_col=6, values_only=True):
            values = tuple(values) + (None,) * 6; stt = stt_text(values[0])
            if not stt: continue
            if stt in result: fail("duplicate official workbook STT")
            result[stt] = {"citizen_id": text(values[1]), "birth_date": text(values[4]), "full_name": text(values[5])}
        return result
    except OSError as exc: raise ValueError("unable to read official workbook") from exc
    finally:
        if book is not None: book.close()
        if sha256_file(path) != before: fail("official workbook changed while reading")


def prediction_index(path: Path) -> dict[tuple[str, str, str, str], dict[str, str]]:
    result = {}
    for row in read_csv(path, ("doc_id", "page", "side", "field", "pred_text")):
        key = (row["doc_id"], row["page"], row["side"], row["field"])
        if key in result: fail("duplicate prediction key")
        result[key] = row
    return result


def normalize(field: str, value: str) -> str | None:
    value = plain_text(value)
    if field == "citizen_id":
        return value if re.fullmatch(r"[0-9]{12}", value) else None
    if field == "birth_date":
        try:
            canonical = datetime.strptime(value.strip(), "%d/%m/%Y").strftime("%d/%m/%Y")
            return canonical if value.strip() == canonical else None
        except ValueError: return None
    if field == "full_name":
        value = " ".join(unicodedata.normalize("NFC", value).split()).casefold()
        return value or None
    return None


def candidate_value(prediction: dict[str, str] | None, numeric: bool = False) -> str:
    if prediction is None: return ""
    return prediction.get("normalized_text", "").strip() if numeric and prediction.get("normalized_text", "").strip() else prediction["pred_text"]


def case_id(source_hash: str, stt: str, field: str) -> str:
    return hashlib.sha256((SCHEMA + "\0" + source_hash + "\0" + stt + "\0" + field).encode()).hexdigest()


def build_candidates(args: argparse.Namespace) -> tuple[list[dict[str, str]], list[dict[str, str]]]:
    manifest = read_csv(getattr(args, "manifest_path", args.run / "review_manifest.csv"), ("doc_id", "page", "side", "field")); mappings = stt_map(args.stt_map)
    official, hashes, predictions = official_rows(args.official_xlsx), source_hashes(getattr(args, "source_index_path", args.run / "source_index.local.csv"), args.source_root), prediction_index(args.predictions)
    included: list[tuple[dict[str, str], str]] = []; ignored: list[dict[str, str]] = []
    for row in manifest:
        key = (row["doc_id"], row["page"], row["side"])
        if key not in mappings or row["doc_id"] not in hashes: fail("manifest mapping or source is invalid")
        stt, disposition = mappings[key]
        if disposition == "EXCLUDE_LAYOUT": ignored.append({"reason": "exclude_layout"}); continue
        if stt not in official: fail("mapped STT absent from official workbook")
        included.append((row, stt))
    by_stt: dict[str, set[str]] = defaultdict(set)
    for row, stt in included: by_stt[stt].add(hashes[row["doc_id"]])
    source_stt: dict[str, set[str]] = defaultdict(set)
    for stt, values in by_stt.items():
        for value in values: source_stt[value].add(stt)
    if any(len(values) != 1 for values in source_stt.values()): fail("included source bytes map to multiple STT")
    canonical_hash = {stt: min(values) for stt, values in by_stt.items()}
    raw_chosen: dict[tuple[str, str], dict[str, str]] = {}
    prior_labels: dict[str, set[str]] = defaultdict(set)
    for row, stt in included:
        label = normalize("citizen_id", row.get("label", "")) if row["field"] == "citizen_id" else None
        if label is not None: prior_labels[stt].add(label)
    if any(len(values) != 1 for values in prior_labels.values()): fail("conflicting prior citizen labels")
    existing_labels = set(prior_labels)
    for row, stt in sorted(included, key=lambda value: (hashes[value[0]["doc_id"]], value[0]["doc_id"], value[0]["page"], value[0]["side"], value[0]["field"])):
        field, source_hash = row["field"], hashes[row["doc_id"]]
        if source_hash != canonical_hash[stt]: ignored.append({"reason": "duplicate_stt_source"}); continue
        if field not in {"citizen_id", "full_name", "birth_day", "birth_month", "birth_year"}: ignored.append({"reason": "unsupported_field"}); continue
        if (stt, field) in raw_chosen: fail("duplicate included target selection")
        raw_chosen[(stt, field)] = row
    rows: list[dict[str, str]] = []
    candidate_keys = {(stt, field) for stt, field in raw_chosen if field in {"citizen_id", "full_name"}}
    candidate_keys.update((stt, "birth_date") for stt, field in raw_chosen if field.startswith("birth_"))
    for stt, field in sorted(candidate_keys):
        reference, source_hash = official[stt][field], canonical_hash[stt]
        if field == "citizen_id" and stt in prior_labels:
            prior = next(iter(prior_labels[stt])); official_label = normalize("citizen_id", reference)
            if official_label is not None and official_label != prior: fail("prior and official citizen references disagree")
            reference = prior
        if normalize(field, reference) is None: continue
        if field == "birth_date":
            parts = []
            for part in ("birth_day", "birth_month", "birth_year"):
                row = raw_chosen.get((stt, part)); key = None if row is None else (row["doc_id"], row["page"], row["side"])
                parts.append(None if key is None else predictions.get((*key, part)))
            candidate = "/".join(candidate_value(part, True) for part in parts)
            scores = [part.get("rec_score", "") for part in parts if part]
            try: score = f"{sum(float(value) for value in scores) / len(scores):.6f}" if scores and all(scores) else ""
            except ValueError: score = ""
        else:
            row = raw_chosen[(stt, field)]; key = (row["doc_id"], row["page"], row["side"])
            prediction = predictions.get((*key, field)); candidate, score = candidate_value(prediction, field == "citizen_id"), "" if prediction is None else prediction.get("rec_score", "")
        train_only = stt in existing_labels
        rows.append({"case_id": case_id(source_hash, stt, field), "source_hash": source_hash, "stt": stt, "field": field, "candidate": safe_text(candidate), "score": score, "reference_label": safe_text(reference), "train_only": "1" if train_only else "0"})
    groups = defaultdict(list)
    for row in rows: groups[row["stt"]].append(row)
    for group in groups.values():
        pinned = any(row["train_only"] == "1" for row in group)
        for row in group: row["train_only"] = "1" if pinned else "0"
    if not rows: fail("no review candidates")
    return rows, ignored


def load_candidates(path: Path) -> list[dict[str, str]]:
    rows = read_csv(path, CANDIDATE_FIELDS)
    if not rows: fail("invalid candidate cases")
    seen = set(); hashes: dict[str, set[str]] = defaultdict(set); pins: dict[str, set[str]] = defaultdict(set)
    for row in rows:
        key = (row["stt"], row["field"])
        if (not HEX64.fullmatch(row["source_hash"]) or not row["stt"].strip() or row["field"] not in FIELDS or normalize(row["field"], row["reference_label"]) is None
                or row["train_only"] not in {"0", "1"} or row["case_id"] != case_id(row["source_hash"], row["stt"], row["field"]) or key in seen): fail("invalid candidate cases")
        seen.add(key); hashes[row["stt"]].add(row["source_hash"]); pins[row["stt"]].add(row["train_only"])
    if any(len(values) != 1 for values in hashes.values()) or any(len(values) != 1 for values in pins.values()): fail("inconsistent candidate person group")
    return rows


def assignments(rows: list[dict[str, str]], seed: bytes) -> list[dict[str, str]]:
    groups: dict[str, list[dict[str, str]]] = defaultdict(list)
    for row in rows: groups[row["stt"]].append(row)
    eligible = {key: value for key, value in groups.items() if any(row["field"] == "citizen_id" and normalize("citizen_id", row["reference_label"]) is not None for row in value)}
    pinned = [key for key, value in eligible.items() if any(row["train_only"] == "1" for row in value)]
    if len(eligible) < 200: fail("requires at least 200 eligible candidate person groups")
    if len(pinned) != EXPECTED_TRAIN_ONLY_GROUPS: fail("unexpected train-only group count")
    rank = lambda key: hmac.new(seed, (groups[key][0]["source_hash"] + "\0" + key).encode(), hashlib.sha256).digest()
    selected = pinned + [key for key in sorted((key for key in eligible if key not in set(pinned)), key=rank)[:200 - len(pinned)]]
    selected_set = set(selected); unpinned = sorted((key for key in selected if key not in set(pinned)), key=rank)
    partition = {key: "train" for key in pinned}
    partition.update({key: "train" for key in unpinned[:120 - len(pinned)]}); partition.update({key: "dev" for key in unpinned[120 - len(pinned):150 - len(pinned)]}); partition.update({key: "holdout" for key in unpinned[150 - len(pinned):]})
    candidate_digest, seed_digest = digest_rows(rows, CANDIDATE_FIELDS), hashlib.sha256(seed).hexdigest()
    output = [{"case_id": row["case_id"], "source_hash": row["source_hash"], "stt": row["stt"], "partition": partition[key], "candidate_digest": candidate_digest, "seed_digest": seed_digest}
              for key in sorted(selected_set) for row in sorted(eligible[key], key=lambda value: value["case_id"])]
    return output


def load_seed(path: Path) -> bytes:
    seed = path.read_bytes()
    if not seed: fail("seed file is empty")
    return seed


def load_split(path: Path, candidates: list[dict[str, str]], seed: bytes) -> tuple[dict[str, str], str, str]:
    actual, expected = read_csv(path, SPLIT_FIELDS), assignments(candidates, seed)
    if actual != expected: fail("split does not match deterministic assignment")
    if any(row["partition"] not in PARTITIONS for row in actual): fail("invalid split partition")
    return {row["case_id"]: row["partition"] for row in actual}, digest_rows(actual, SPLIT_FIELDS), hashlib.sha256(seed).hexdigest()


def preflight(root: Path, *paths: Path) -> None:
    for path in paths: local_path(root, path)


def candidate_inputs(args: argparse.Namespace, root: Path) -> None:
    args.run = existing_local_path(root, args.run, True); args.manifest_path = existing_local_path(root, args.run / "review_manifest.csv"); args.source_index_path = existing_local_path(root, args.run / "source_index.local.csv"); args.stt_map = existing_local_path(root, args.stt_map); args.predictions = existing_local_path(root, args.predictions)


def sealed_inputs(args: argparse.Namespace, root: Path, review: bool = False) -> None:
    args.candidates = existing_local_path(root, args.candidates); args.seed = existing_local_path(root, args.seed); args.split = existing_local_path(root, args.split)
    if review: args.review_xlsx = existing_local_path(root, args.review_xlsx)


def seal_split(args: argparse.Namespace) -> None:
    root = local_root(args.local_root); args.candidates = existing_local_path(root, args.candidates); args.seed = existing_local_path(root, args.seed); rows = load_candidates(args.candidates); output = assignments(rows, load_seed(args.seed)); write_csv(root, args.out, SPLIT_FIELDS, output)
    print("sealed cohort=train:120 dev:30 holdout:50")


def atomic_workbook(root: Path, path: Path, book: Workbook) -> None:
    path = local_path(root, path); fd, temporary = tempfile.mkstemp(prefix=".ocr-", suffix=".xlsx", dir=root); os.close(fd)
    try:
        book.save(temporary); os.chmod(temporary, 0o600); os.link(temporary, path)
    except FileExistsError as exc: raise ValueError("refusing to overwrite output") from exc
    finally: Path(temporary).unlink(missing_ok=True)


def workbook(rows: list[dict[str, str]], partition: str, metadata: dict[str, str]) -> Workbook:
    book = Workbook(); sheet = book.active; sheet.title = "Đánh giá"; sheet.append(HEADERS)
    for row in rows:
        sheet.append((row["case_id"], safe_text(row["stt"]), row["field"], safe_text(row["candidate"]), safe_text(row["score"]), safe_text(row["reference_label"]), "", "CHƯA DUYỆT", "", "", "CHƯA DUYỆT", "", "", partition))
    for column in (2, 4, 6, 7, 9, 12):
        for row in range(2, sheet.max_row + 1): sheet.cell(row, column).number_format = "@"
    validation = DataValidation(type="list", formula1='"' + ",".join(STATUS) + '"', allow_blank=False); sheet.add_data_validation(validation); validation.add(f"H2:H{sheet.max_row}"); validation.add(f"K2:K{sheet.max_row}")
    meta = book.create_sheet("_metadata"); meta.sheet_state = "hidden"
    for key, value in metadata.items(): meta.append((key, value))
    return book


def review_xlsx(args: argparse.Namespace) -> None:
    root = local_root(args.local_root); sealed_inputs(args, root); candidates = load_candidates(args.candidates); seed = load_seed(args.seed); split, split_digest, seed_digest = load_split(args.split, candidates, seed)
    rows = sorted((row for row in candidates if split.get(row["case_id"]) == args.partition), key=lambda row: row["case_id"])
    if not rows: fail("review partition has no cases")
    expected_digest = digest_rows([{ "case_id": row["case_id"]} for row in rows], ("case_id",))
    atomic_workbook(root, args.out, workbook(rows, args.partition, {"schema": SCHEMA, "partition": args.partition, "split_digest": split_digest, "seed_digest": seed_digest, "expected_case_digest": expected_digest}))
    print(f"review_cases={len(rows)} partition={args.partition}")


def preview_xlsx(args: argparse.Namespace) -> None:
    root = local_root(args.local_root); candidate_inputs(args, root); preflight(root, args.out, args.ignored_out); rows, ignored = build_candidates(args); expected_digest = digest_rows([{ "case_id": row["case_id"]} for row in sorted(rows, key=lambda row: row["case_id"])], ("case_id",))
    atomic_workbook(root, args.out, workbook(sorted(rows, key=lambda row: row["case_id"]), "preview", {"schema": SCHEMA, "partition": "preview", "expected_case_digest": expected_digest}))
    write_csv(root, args.ignored_out, ("reason",), ignored); print(f"preview_cases={len(rows)}")


def cer(left: str, right: str) -> int:
    previous = list(range(len(right) + 1))
    for index, char in enumerate(left, 1):
        current = [index]
        for other_index, other in enumerate(right, 1): current.append(min(current[-1] + 1, previous[other_index] + 1, previous[other_index - 1] + (char != other)))
        previous = current
    return previous[-1]


def evaluate(args: argparse.Namespace) -> None:
    root = local_root(args.local_root); sealed_inputs(args, root, True); candidates = load_candidates(args.candidates); seed = load_seed(args.seed); split, split_digest, seed_digest = load_split(args.split, candidates, seed)
    book = load_workbook(args.review_xlsx, read_only=True, data_only=False)
    try:
        if set(book.sheetnames) != {"Đánh giá", "_metadata"}: fail("unexpected review workbook sheets")
        for sheet in book.worksheets:
            if any(cell.data_type == "f" for row in sheet.iter_rows() for cell in row): fail("review workbook formulas are not allowed")
        meta_rows = list(book["_metadata"].iter_rows(values_only=True)); metadata = {text(row[0]): text(row[1]) for row in meta_rows if row[0] is not None}
        if len(metadata) != len(meta_rows) or any(len(row) > 2 and any(value is not None for value in row[2:]) for row in meta_rows): fail("invalid review metadata")
        expected = {case_id for case_id, partition in split.items() if partition == args.partition}; expected_digest = digest_rows([{ "case_id": case_id} for case_id in sorted(expected)], ("case_id",))
        needed = {"schema": SCHEMA, "partition": args.partition, "split_digest": split_digest, "seed_digest": seed_digest, "expected_case_digest": expected_digest}
        if metadata != needed: fail("review workbook metadata mismatch")
        sheet = book["Đánh giá"]
        if tuple(cell.value for cell in next(sheet.iter_rows(min_row=1, max_row=1))) != HEADERS: fail("review workbook schema mismatch")
        by_case, seen = {row["case_id"]: row for row in candidates}, set(); metrics = defaultdict(lambda: [0, 0, 0, 0])
        for cells in sheet.iter_rows(min_row=2):
            if any(cell.value not in (None, "") and cell.data_type != "s" for cell in cells[:len(HEADERS)]): fail("protected review cells must remain text")
            values = tuple("" if cell.value is None else str(cell.value) for cell in cells) + ("",) * len(HEADERS)
            case, stt, field, candidate, score, reference, approved, primary_status, primary_reviewer, primary_time, secondary_status, secondary_reviewer, secondary_time, partition = values[:len(HEADERS)]
            base = by_case.get(case)
            if not base or case in seen or case not in expected or (safe_text(base["stt"]), base["field"], safe_text(base["candidate"]), safe_text(base["score"]), safe_text(base["reference_label"]), args.partition) != (stt, field, candidate, score, reference, partition): fail("review workbook candidate mismatch")
            seen.add(case)
            if primary_status not in STATUS or secondary_status not in STATUS: fail("invalid review status")
            primary_confirmed, secondary_confirmed = primary_status == "ĐÃ XÁC NHẬN", secondary_status == "ĐÃ XÁC NHẬN"
            if args.partition == "holdout" and primary_confirmed != secondary_confirmed: fail("holdout reviewer disagreement")
            if not primary_confirmed: continue
            if not primary_reviewer.strip() or not primary_time.strip(): fail("confirmed primary review is incomplete")
            if args.partition == "holdout":
                if not secondary_reviewer.strip() or not secondary_time.strip() or reviewer_id(primary_reviewer) == reviewer_id(secondary_reviewer): fail("holdout second review is incomplete")
                valid_timestamp(secondary_time)
            valid_timestamp(primary_time)
            approved_normalized = normalize(field, approved)
            if approved_normalized is None: fail("confirmed review label is invalid")
            prediction_normalized = normalize(field, candidate); metrics[field][0] += 1
            metrics[field][1] += int(prediction_normalized == approved_normalized)
            metrics[field][2] += cer(prediction_normalized or "", approved_normalized); metrics[field][3] += len(approved_normalized)
        if seen != expected: fail("review workbook is missing expected cases")
    finally: book.close()
    output = []
    for field in FIELDS:
        count, exact, distance, chars = metrics[field]
        output.append({"field": field, "verified": str(count), "exact_matches": str(exact), "exact_match": "" if not count else f"{exact / count:.6f}", "cer": "" if not chars else f"{distance / chars:.6f}"})
    write_csv(root, args.out, ("field", "verified", "exact_matches", "exact_match", "cer"), output)
    print("metrics=" + " ".join(f"{row['field']}:{row['verified']}" for row in output))


def reviewer_id(value: str) -> str: return " ".join(unicodedata.normalize("NFC", value).split()).casefold()


def valid_timestamp(value: str) -> None:
    try:
        parsed = datetime.fromisoformat(value.replace("Z", "+00:00"))
        if parsed.tzinfo is None or parsed.utcoffset().total_seconds() != 0: raise ValueError
    except ValueError: fail("invalid reviewer UTC timestamp")


def self_test() -> None:
    with tempfile.TemporaryDirectory() as temporary:
        root = Path(temporary); local = root / "private"; local_root(local); source = root / "source"; source.mkdir(); run = local / "run"; run.mkdir()
        expected_repo=repo_root(); previous_cwd=Path.cwd(); os.chdir(root)
        try: assert repo_root()==expected_repo
        finally: os.chdir(previous_cwd)
        index=[]; manifest=[]; mapping=[]; predictions=[]
        for number in range(201):
            doc, stt = f"d{number:03d}", str(number + 1); (source / f"{doc}.bin").write_bytes(doc.encode()); index.append({"doc_id":doc,"source_path":f"{doc}.bin"})
            mapping.append({"doc_id":doc,"page":"1","side":"1","stt":stt,"disposition":"INCLUDE"})
            for field, value in (("citizen_id", ""), ("full_name", "sample"), ("birth_day", ""), ("birth_month", ""), ("birth_year", "")):
                manifest.append({"doc_id":doc,"page":"1","side":"1","field":field,"label":f"000000000{number:03d}" if number < 16 and field == "citizen_id" else ""})
                if not (number == 0 and field in {"full_name", "birth_year"}): predictions.append({"doc_id":doc,"page":"1","side":"1","field":field,"pred_text":"=unsafe" if number == 1 and field == "full_name" else value,"normalized_text":"","rec_score":"0.9"})
        manifest.append({"doc_id":"d000","page":"1","side":"2","field":"full_name","label":""}); mapping.append({"doc_id":"d000","page":"1","side":"2","stt":"","disposition":"EXCLUDE_LAYOUT"})
        def csv_file(path, fields, rows):
            with path.open("w", encoding="utf-8", newline="") as handle: writer=csv.DictWriter(handle,fieldnames=fields); writer.writeheader(); writer.writerows(rows)
        csv_file(run/"source_index.local.csv",("doc_id","source_path"),index); csv_file(run/"review_manifest.csv",("doc_id","page","side","field","label"),manifest); csv_file(local/"map.csv",("doc_id","page","side","stt","disposition"),mapping); csv_file(local/"pred.csv",("doc_id","page","side","field","pred_text","normalized_text","rec_score"),predictions)
        official=root/"official.xlsx"; book=Workbook(); sheet=book.active; sheet.title="1.Thông tin chung"
        for number in range(201): sheet.cell(number+8,1).value=str(number+1); sheet.cell(number+8,2).value="" if number < 16 else f"000000000{number:03d}"; sheet.cell(number+8,5).value="01/01/2000"; sheet.cell(number+8,6).value="Sample"
        book.save(official); official_hash=sha256_file(official); assert len(official_rows(official)) == 201 and sha256_file(official)==official_hash
        try: official_input(Path(__file__)); assert False
        except ValueError: pass
        args=argparse.Namespace(run=run,stt_map=local/"map.csv",official_xlsx=official,source_root=source,predictions=local/"pred.csv")
        rows, ignored=build_candidates(args); assert len(rows)==603; assert len(ignored)==1; assert any(not row["candidate"] for row in rows); assert any(row["candidate"].startswith("\u200b=") for row in rows)
        duplicate_mapping=[dict(row) for row in mapping]; duplicate_mapping[-1]={"doc_id":"d000","page":"1","side":"2","stt":"1","disposition":"INCLUDE"}; csv_file(local/"duplicate-map.csv",("doc_id","page","side","stt","disposition"),duplicate_mapping)
        try: build_candidates(argparse.Namespace(**{**vars(args),"stt_map":local/"duplicate-map.csv"})); assert False
        except ValueError: pass
        alternate_source=root/"alternate-source"; alternate_source.mkdir(); (alternate_source/"a.bin").write_bytes(b"a"); (alternate_source/"b.bin").write_bytes(b"b")
        alternate_run=root/"alternate-run"; alternate_run.mkdir(); csv_file(alternate_run/"source_index.local.csv",("doc_id","source_path"),[{"doc_id":"a","source_path":"a.bin"},{"doc_id":"b","source_path":"b.bin"}]); csv_file(alternate_run/"review_manifest.csv",("doc_id","page","side","field","label"),[{"doc_id":"a","page":"1","side":"1","field":"citizen_id","label":"000000000000"},{"doc_id":"b","page":"1","side":"1","field":"citizen_id","label":"000000000000"}]); csv_file(root/"alternate-map.csv",("doc_id","page","side","stt","disposition"),[{"doc_id":"a","page":"1","side":"1","stt":"1","disposition":"INCLUDE"},{"doc_id":"b","page":"1","side":"1","stt":"1","disposition":"INCLUDE"}]); csv_file(root/"alternate-pred.csv",("doc_id","page","side","field","pred_text"),[{"doc_id":"a","page":"1","side":"1","field":"citizen_id","pred_text":""},{"doc_id":"b","page":"1","side":"1","field":"citizen_id","pred_text":""}])
        alternate_rows, alternate_ignored=build_candidates(argparse.Namespace(run=alternate_run,stt_map=root/"alternate-map.csv",official_xlsx=official,source_root=alternate_source,predictions=root/"alternate-pred.csv")); assert len(alternate_rows)==1 and len(alternate_ignored)==1
        csv_file(root/"ambiguous-map.csv",("doc_id","page","side","stt","disposition"),[{"doc_id":"a","page":"1","side":"1","stt":"1","disposition":"INCLUDE"},{"doc_id":"a","page":"1","side":"2","stt":"2","disposition":"INCLUDE"}]); csv_file(alternate_run/"review_manifest.csv",("doc_id","page","side","field","label"),[{"doc_id":"a","page":"1","side":"1","field":"citizen_id","label":""},{"doc_id":"a","page":"1","side":"2","field":"citizen_id","label":""}])
        try: build_candidates(argparse.Namespace(run=alternate_run,stt_map=root/"ambiguous-map.csv",official_xlsx=official,source_root=alternate_source,predictions=root/"alternate-pred.csv")); assert False
        except ValueError: pass
        candidates_path=local/"candidates.csv"; write_csv(local,candidates_path,CANDIDATE_FIELDS,rows); assert local.stat().st_mode & 0o777 == 0o700 and candidates_path.stat().st_mode & 0o777 == 0o600 and any(row["candidate"].startswith("\u200b=") for row in read_csv(candidates_path,CANDIDATE_FIELDS))
        try: local_path(local, root/"escape.csv"); assert False
        except ValueError: pass
        for invalid_path in (official, local/"missing.csv"):
            try: existing_local_path(local, invalid_path); assert False
            except ValueError: pass
        symlink=local/"linked.csv"; symlink.symlink_to(official)
        try: existing_local_path(local, symlink); assert False
        except ValueError: pass
        symlink_run=local/"symlink-run"; symlink_run.mkdir(); (symlink_run/"review_manifest.csv").symlink_to(alternate_run/"review_manifest.csv"); csv_file(symlink_run/"source_index.local.csv",("doc_id","source_path"),[])
        try: candidate_inputs(argparse.Namespace(run=symlink_run,stt_map=local/"map.csv",predictions=local/"pred.csv"),local); assert False
        except ValueError: pass
        for changed in (lambda values: values.__setitem__(0,{**values[0],"case_id":"0"*64}), lambda values: values.append(dict(values[0])), lambda values: values.__setitem__(1,{**values[1],"source_hash":"f"*64,"case_id":case_id("f"*64,values[1]["stt"],values[1]["field"])})):
            bad_rows=[dict(row) for row in rows]; changed(bad_rows); bad_candidates=local/f"bad-candidates-{len(list(local.glob('bad-candidates-*')))}.csv"; write_csv(local,bad_candidates,CANDIDATE_FIELDS,bad_rows)
            try: load_candidates(bad_candidates); assert False
            except ValueError: pass
        seed=local/"seed"; seed.write_bytes(b"seed")
        fifteen=[dict(row) for row in rows]
        for row in fifteen:
            if row["stt"]=="16": row["train_only"]="0"
        try: assignments(fifteen,load_seed(seed)); assert False
        except ValueError: pass
        split_a,split_b=local/"a.csv",local/"b.csv"; seal_split(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,out=split_a)); seal_split(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,out=split_b)); assert split_a.read_bytes()==split_b.read_bytes()
        split=read_csv(split_a,SPLIT_FIELDS); assert sum(row["partition"]=="train" for row in split)==360 and all(row["partition"]=="train" for row in split if int(row["stt"])<=16)
        swapped=[dict(row) for row in split]; train_group=next((row["source_hash"],row["stt"]) for row in swapped if row["partition"]=="train"); holdout_group=next((row["source_hash"],row["stt"]) for row in swapped if row["partition"]=="holdout")
        for row in swapped:
            if (row["source_hash"],row["stt"])==train_group: row["partition"]="holdout"
            elif (row["source_hash"],row["stt"])==holdout_group: row["partition"]="train"
        bad=local/"bad.csv"; write_csv(local,bad,SPLIT_FIELDS,swapped)
        try: load_split(bad,rows,load_seed(seed)); assert False
        except ValueError: pass
        review=local/"holdout.xlsx"; review_xlsx(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,split=split_a,partition="holdout",out=review)); check=load_workbook(review)
        assert review.stat().st_mode & 0o777 == 0o600 and check["Đánh giá"].max_row==151 and check["_metadata"].sheet_state=="hidden"
        for row in range(2,check["Đánh giá"].max_row+1):
            if check["Đánh giá"].cell(row,3).value=="citizen_id":
                check["Đánh giá"].cell(row,7).value="000000000000"; check["Đánh giá"].cell(row,8).value="ĐÃ XÁC NHẬN"; check["Đánh giá"].cell(row,9).value="one"; check["Đánh giá"].cell(row,10).value="2026-01-01T00:00:00Z"; check["Đánh giá"].cell(row,11).value="ĐÃ XÁC NHẬN"; check["Đánh giá"].cell(row,12).value="two"; check["Đánh giá"].cell(row,13).value="2026-01-01T00:00:00Z"; break
        check.save(review); metrics=local/"metrics.csv"; evaluate(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,split=split_a,review_xlsx=review,partition="holdout",out=metrics)); assert read_csv(metrics,("field","cer"))[0]["cer"] == "1.000000"
        for kind in ("same-reviewer","one-sided","numeric"):
            broken=load_workbook(review)
            for row in range(2,broken["Đánh giá"].max_row+1):
                if broken["Đánh giá"].cell(row,8).value=="ĐÃ XÁC NHẬN":
                    if kind=="same-reviewer": broken["Đánh giá"].cell(row,12).value=" ONE "
                    elif kind=="one-sided": broken["Đánh giá"].cell(row,11).value="CHƯA DUYỆT"
                    else: broken["Đánh giá"].cell(row,7).value=123
                    break
            broken_path=local/f"{kind}.xlsx"; broken.save(broken_path)
            try: evaluate(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,split=split_a,review_xlsx=broken_path,partition="holdout",out=local/f"{kind}.csv")); assert False
            except ValueError: pass
        invalid=load_workbook(review)
        for row in range(2,invalid["Đánh giá"].max_row+1):
            if invalid["Đánh giá"].cell(row,8).value=="ĐÃ XÁC NHẬN": invalid["Đánh giá"].cell(row,7).value="invalid"; break
        invalid.save(local/"invalid.xlsx")
        try: evaluate(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,split=split_a,review_xlsx=local/"invalid.xlsx",partition="holdout",out=local/"invalid.csv")); assert False
        except ValueError: pass
        deleted=load_workbook(review); deleted["Đánh giá"].delete_rows(2); deleted.save(local/"deleted.xlsx")
        try: evaluate(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,split=split_a,review_xlsx=local/"deleted.xlsx",partition="holdout",out=local/"deleted.csv")); assert False
        except ValueError: pass
        extra=load_workbook(review); extra["Đánh giá"].append(["extra"] * len(HEADERS)); extra.save(local/"extra.xlsx")
        try: evaluate(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,split=split_a,review_xlsx=local/"extra.xlsx",partition="holdout",out=local/"extra.csv")); assert False
        except ValueError: pass
        preview=local/"preview.xlsx"; preview_xlsx(argparse.Namespace(**vars(args),local_root=local,out=preview,ignored_out=local/"ignored.csv")); preview_book=load_workbook(preview); assert any(str(cell.value).startswith("\u200b=") and cell.data_type=="s" for cell in preview_book["Đánh giá"]["D"])
        try: evaluate(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,split=split_a,review_xlsx=preview,partition="holdout",out=local/"preview.csv")); assert False
        except ValueError: pass
    print("self-test passed")


def parse_args() -> argparse.Namespace:
    parser=argparse.ArgumentParser(description="Local OCR review benchmark"); parser.add_argument("--self-test",action="store_true"); commands=parser.add_subparsers(dest="command")
    def common(p): p.add_argument("--local-root",type=Path,required=True)
    p=commands.add_parser("candidates"); common(p); p.add_argument("--run",type=Path,required=True); p.add_argument("--stt-map",type=Path,required=True); p.add_argument("--official-xlsx",type=Path,required=True); p.add_argument("--source-root",type=Path,required=True); p.add_argument("--predictions",type=Path,required=True); p.add_argument("--out",type=Path,required=True); p.add_argument("--ignored-out",type=Path,required=True)
    p=commands.add_parser("seal-split"); common(p); p.add_argument("--candidates",type=Path,required=True); p.add_argument("--seed",type=Path,required=True); p.add_argument("--out",type=Path,required=True)
    p=commands.add_parser("review-xlsx"); common(p); p.add_argument("--candidates",type=Path,required=True); p.add_argument("--seed",type=Path,required=True); p.add_argument("--split",type=Path,required=True); p.add_argument("--partition",choices=PARTITIONS,required=True); p.add_argument("--out",type=Path,required=True)
    p=commands.add_parser("preview-xlsx"); common(p); p.add_argument("--run",type=Path,required=True); p.add_argument("--stt-map",type=Path,required=True); p.add_argument("--official-xlsx",type=Path,required=True); p.add_argument("--source-root",type=Path,required=True); p.add_argument("--predictions",type=Path,required=True); p.add_argument("--out",type=Path,required=True); p.add_argument("--ignored-out",type=Path,required=True)
    p=commands.add_parser("evaluate"); common(p); p.add_argument("--candidates",type=Path,required=True); p.add_argument("--seed",type=Path,required=True); p.add_argument("--split",type=Path,required=True); p.add_argument("--review-xlsx",type=Path,required=True); p.add_argument("--partition",choices=PARTITIONS,default="holdout"); p.add_argument("--out",type=Path,required=True)
    return parser.parse_args()


def main() -> None:
    args=parse_args()
    if args.self_test: self_test(); return
    if not args.command: fail("choose a command")
    if args.command=="candidates":
        root=local_root(args.local_root); candidate_inputs(args,root); preflight(root,args.out,args.ignored_out); rows,ignored=build_candidates(args); write_csv(root,args.out,CANDIDATE_FIELDS,rows); write_csv(root,args.ignored_out,("reason",),ignored); print(f"candidates={len(rows)}")
    else: {"seal-split":seal_split,"review-xlsx":review_xlsx,"preview-xlsx":preview_xlsx,"evaluate":evaluate}[args.command](args)


if __name__=="__main__":
    try: main()
    except (ValueError,OSError) as exc: print(f"error: {exc}"); raise SystemExit(2)
