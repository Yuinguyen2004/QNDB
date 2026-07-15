#!/usr/bin/env python3
"""Private local OCR review cohort tooling; terminal output is aggregate-only."""
from __future__ import annotations

import argparse
import csv
import hashlib
import hmac
import io
import json
import os
import re
import subprocess
import sys
import tempfile
import unicodedata
from collections import defaultdict
from datetime import date, datetime
from pathlib import Path

from openpyxl import Workbook, load_workbook
from openpyxl.worksheet.datavalidation import DataValidation

from controlled_original_preflight import ControlledOriginals, inspect_controlled_originals
from workspace_preflight import ensure_encrypted_workspace

SCHEMA = "ocr-review-v4"
FIELDS = ("citizen_id", "birth_date", "full_name")
PARTITIONS = ("train", "dev", "holdout")
STATUS = ("CHƯA DUYỆT", "ĐÃ XÁC NHẬN", "TỪ CHỐI", "KHÔNG ÁP DỤNG")
HEADERS = ("Mã ca", "STT", "Trường", "Ứng viên OCR", "Điểm OCR", "Nhãn tham chiếu", "Nhãn đã duyệt", "Trạng thái chính", "Người duyệt chính", "Duyệt chính UTC", "Trạng thái phụ", "Người duyệt phụ", "Duyệt phụ UTC", "Phân vùng")
LEDGER_FIELDS = ("ledger_version", "opaque_ref", "stt", "reason_category", "workbook_snapshot_sha256", "scan_reader_1", "scan_value_1", "scan_reader_2", "scan_value_2", "official_record_owner", "owner_confirmed_value", "resolved_citizen_id", "approval_state", "approved_at_utc", "out_of_band_confirmed")
PROVENANCE_FIELDS = ("source_inventory_sha256", "workbook_sha256", "ledger_version", "ledger_sha256", "precedence")
CANDIDATE_FIELDS = ("case_id", "source_hash", "stt", "field", "candidate", "score", "reference_label", "train_only", *PROVENANCE_FIELDS)
SPLIT_FIELDS = ("case_id", "source_hash", "stt", "partition", "candidate_digest", "seed_digest")
PRECEDENCE = "workbook-or-approved-ledger-v1"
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
    root = ensure_encrypted_workspace(path)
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


def local_path(root: Path, path: Path) -> Path:
    lexical = Path(os.path.abspath(path))
    if not lexical.is_relative_to(root): fail("output path escapes local root")
    current = lexical
    while current != root:
        if os.path.lexists(current) and current.is_symlink(): fail("output path contains symlink")
        current = current.parent
    try: resolved = lexical.resolve()
    except OSError as exc: raise ValueError("invalid output path") from exc
    if lexical != resolved or not resolved.is_relative_to(root): fail("output path escapes local root")
    if os.path.lexists(lexical): fail("refusing to overwrite output")
    return lexical


def atomic_outputs(root: Path, outputs: list[tuple[Path, bytes]]) -> None:
    destinations = [local_path(root, path) for path, _ in outputs]
    if len(set(destinations)) != len(destinations): fail("duplicate output path")
    staging = Path(tempfile.mkdtemp(prefix=".ocr-", dir=root)); staged: list[Path] = []; published: list[Path] = []; created: list[Path] = []
    try:
        for _, payload in outputs:
            fd, temporary = tempfile.mkstemp(prefix="output-", dir=staging)
            staged.append(Path(temporary))
            with os.fdopen(fd, "wb") as handle: handle.write(payload); handle.flush(); os.fsync(handle.fileno())
            os.chmod(temporary, 0o600)
        for path, temporary in zip(destinations, staged):
            missing = []; parent = path.parent
            while parent != root and not parent.exists(): missing.append(parent); parent = parent.parent
            path.parent.mkdir(parents=True, exist_ok=True)
            for directory in reversed(missing): os.chmod(directory, 0o700); created.append(directory)
            os.link(temporary, path); published.append(path)
    except FileExistsError as exc:
        for path in published: path.unlink(missing_ok=True)
        for directory in reversed(created):
            directory.rmdir()
        raise ValueError("refusing to overwrite output") from exc
    except Exception:
        for path in published: path.unlink(missing_ok=True)
        for directory in reversed(created):
            directory.rmdir()
        raise
    finally:
        for temporary in staged: temporary.unlink(missing_ok=True)
        staging.rmdir()


def csv_bytes(fields: tuple[str, ...], rows: list[dict[str, str]]) -> bytes:
    output = io.StringIO(); writer = csv.DictWriter(output, fieldnames=fields, extrasaction="ignore"); writer.writeheader(); writer.writerows(rows)
    return output.getvalue().encode()


def write_csv(root: Path, path: Path, fields: tuple[str, ...], rows: list[dict[str, str]]) -> None:
    atomic_outputs(root, [(path, csv_bytes(fields, rows))])


def source_hashes(path: Path, source_root: Path) -> tuple[dict[str, str], ControlledOriginals]:
    sources: dict[str, Path] = {}
    for row in read_csv(path, ("doc_id", "source_path")):
        doc_id = row["doc_id"].strip()
        if not doc_id or doc_id in sources: fail("invalid or duplicate source document id")
        sources[doc_id] = Path(row["source_path"])
    snapshot = inspect_controlled_originals(source_root, list(sources.values()), "pdf")
    return {doc_id: snapshot.sha256_for(source_root / source) for doc_id, source in sources.items()}, snapshot


def stt_map(path: Path) -> dict[tuple[str, str, str], tuple[str, str]]:
    result: dict[tuple[str, str, str], tuple[str, str]] = {}
    for row in read_csv(path, ("doc_id", "page", "side", "stt", "disposition")):
        key, stt, disposition = (row["doc_id"].strip(), row["page"].strip(), row["side"].strip()), stt_text(row["stt"]), row["disposition"].strip()
        if not all(key) or key in result or disposition not in {"INCLUDE", "EXCLUDE_LAYOUT"} or (disposition == "INCLUDE" and not stt): fail("invalid reviewed STT mapping")
        result[key] = (stt, disposition)
    return result


def strict_csv(path: Path, fields: tuple[str, ...]) -> list[dict[str, str]]:
    try:
        with path.open(encoding="utf-8", newline="") as handle:
            reader = csv.DictReader(handle)
            if tuple(reader.fieldnames or ()) != fields: fail("invalid private ledger schema")
            rows = []
            for row in reader:
                if None in row or any(value is None for value in row.values()): fail("invalid private ledger row")
                rows.append({field: row[field] for field in fields})
            return rows
    except OSError as exc: raise ValueError("unable to read private ledger") from exc


def ledger_text(value: str, required: bool = True) -> str:
    value = " ".join(unicodedata.normalize("NFC", value).split())
    if (required and not value) or (value and value[:1] in "=+-@") or any(unicodedata.category(char).startswith("C") for char in value): fail("invalid private ledger value")
    return value


def canonical_utc(value: str) -> str:
    try:
        parsed = datetime.fromisoformat(value.replace("Z", "+00:00"))
        if parsed.tzinfo is None or parsed.utcoffset().total_seconds() != 0: raise ValueError
        return parsed.isoformat().replace("+00:00", "Z")
    except ValueError: fail("invalid ledger approval timestamp")


def load_ledger(path: Path, workbook_sha256: str) -> tuple[dict[str, dict[str, str]], str, str]:
    raw_rows = strict_csv(path, LEDGER_FIELDS)
    if not raw_rows: fail("private ledger is empty")
    rows: list[dict[str, str]] = []; by_stt: dict[str, dict[str, str]] = {}; refs = set(); versions = set()
    for raw in raw_rows:
        row = {field: ledger_text(raw[field], False) for field in LEDGER_FIELDS}
        row["ledger_version"] = ledger_text(raw["ledger_version"])
        row["opaque_ref"] = ledger_text(raw["opaque_ref"])
        row["stt"] = stt_text(raw["stt"])
        if not row["stt"] or row["stt"] in by_stt or row["opaque_ref"] in refs: fail("invalid or duplicate ledger reference")
        if row["reason_category"] not in {"blank", "invalid", "conflict"} or row["approval_state"] not in {"APPROVED", "INCOMPLETE", "DISPUTED"}: fail("invalid ledger resolution state")
        if not HEX64.fullmatch(row["workbook_snapshot_sha256"]) or row["workbook_snapshot_sha256"] != workbook_sha256: fail("ledger workbook snapshot mismatch")
        if row["approval_state"] == "APPROVED":
            identities = tuple(reviewer_id(row[field]) for field in ("scan_reader_1", "scan_reader_2", "official_record_owner"))
            values = tuple(normalize("citizen_id", row[field]) for field in ("scan_value_1", "scan_value_2", "owner_confirmed_value", "resolved_citizen_id"))
            if any(not identity for identity in identities) or len(set(identities)) != 3 or any(value is None for value in values) or len(set(values)) != 1 or row["out_of_band_confirmed"] != "1": fail("approved ledger resolution is incomplete")
            row["scan_reader_1"], row["scan_reader_2"], row["official_record_owner"] = identities
            row["scan_value_1"], row["scan_value_2"], row["owner_confirmed_value"], row["resolved_citizen_id"] = values
            row["approved_at_utc"] = canonical_utc(row["approved_at_utc"])
        else:
            if row["resolved_citizen_id"] or row["approved_at_utc"] or row["out_of_band_confirmed"] not in {"", "0"}: fail("unapproved ledger resolution claims approval")
            for field in ("scan_reader_1", "scan_reader_2", "official_record_owner"):
                row[field] = reviewer_id(row[field]) if row[field] else ""
        by_stt[row["stt"]] = row; refs.add(row["opaque_ref"]); versions.add(row["ledger_version"]); rows.append(row)
    if len(versions) != 1: fail("mixed ledger versions")
    digest_fields = tuple(field for field in LEDGER_FIELDS if "sha256" not in field and "digest" not in field)
    payload = [{field: row[field] for field in digest_fields} for row in sorted(rows, key=lambda item: (item["stt"], item["opaque_ref"]))]
    ledger_sha256 = hashlib.sha256(json.dumps(payload, ensure_ascii=False, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return by_stt, next(iter(versions)), ledger_sha256


def source_inventory_sha256(hashes: dict[str, str], mappings: dict[tuple[str, str, str], tuple[str, str]], by_stt: dict[str, set[str]]) -> str:
    records = [{"kind": "source", "doc_id": doc_id, "source_hash": source_hash} for doc_id, source_hash in hashes.items()]
    records.extend({"kind": "mapping", "doc_id": key[0], "page": key[1], "side": key[2], "stt": value[0], "disposition": value[1]} for key, value in mappings.items())
    records.extend({"kind": "group", "stt": stt, "source_hash": source_hash, "canonical": source_hash == min(source_hashes)} for stt, source_hashes in by_stt.items() for source_hash in source_hashes)
    payload = json.dumps(sorted(records, key=lambda item: json.dumps(item, ensure_ascii=False, sort_keys=True)), ensure_ascii=False, sort_keys=True, separators=(",", ":"))
    return hashlib.sha256(payload.encode()).hexdigest()


def authoritative_citizen_id(workbook_value: str, ledger_row: dict[str, str] | None) -> tuple[str | None, bool]:
    workbook_text, workbook_normalized = text(workbook_value), normalize("citizen_id", text(workbook_value))
    if ledger_row is None:
        return workbook_normalized, False
    state, reason = ledger_row["approval_state"], ledger_row["reason_category"]
    actual_reason = "blank" if not workbook_text else "invalid" if workbook_normalized is None else "conflict"
    if reason != actual_reason: fail("ledger reason does not match workbook state")
    if state != "APPROVED":
        return None, False
    resolved = ledger_row["resolved_citizen_id"]
    if reason == "conflict" and resolved == workbook_normalized: fail("ledger conflict does not change workbook truth")
    return resolved, reason == "conflict"


def official_rows(source) -> dict[str, dict[str, str]]:
    book = None
    try:
        book = load_workbook(source, read_only=True, data_only=True)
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


def controlled_location(args: argparse.Namespace, snapshot: ControlledOriginals) -> None:
    repo = repo_root()
    if repo is None:
        return
    local = Path(getattr(args, "local_root", "")).resolve() if getattr(args, "local_root", None) else None
    if any(path.is_relative_to(repo) and (local is None or not path.is_relative_to(local)) for path in snapshot.paths):
        fail("controlled original inside repository must be in encrypted local root")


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
    snapshots: list[ControlledOriginals] = []
    try:
        workbook_snapshot = inspect_controlled_originals(args.official_root, [args.official_xlsx], "xlsx"); snapshots.append(workbook_snapshot)
        workbook_sha256 = workbook_snapshot.sha256_for(workbook_snapshot.paths[0])
        ledger, ledger_version, ledger_sha256 = load_ledger(args.ledger, workbook_sha256)
        hashes, source_snapshot = source_hashes(getattr(args, "source_index_path", args.run / "source_index.local.csv"), args.source_root); snapshots.append(source_snapshot)
        controlled_location(args, workbook_snapshot); controlled_location(args, source_snapshot)
        manifest = read_csv(getattr(args, "manifest_path", args.run / "review_manifest.csv"), ("doc_id", "page", "side", "field")); mappings = stt_map(args.stt_map)
        with workbook_snapshot.open_read(workbook_snapshot.paths[0]) as workbook_source:
            official = official_rows(workbook_source)
        if any(stt not in official for stt in ledger): fail("ledger STT absent from official workbook")
        predictions = prediction_index(args.predictions)
        included: list[tuple[dict[str, str], str]] = []; ignored: list[dict[str, str]] = []
        if any(key[0] not in hashes for key in mappings): fail("mapping source is absent from source inventory")
        if any(disposition == "INCLUDE" and stt not in official for stt, disposition in mappings.values()): fail("mapped STT absent from official workbook")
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
        inventory_sha256 = source_inventory_sha256(hashes, mappings, by_stt)
        provenance = {"source_inventory_sha256": inventory_sha256, "workbook_sha256": workbook_sha256, "ledger_version": ledger_version, "ledger_sha256": ledger_sha256, "precedence": PRECEDENCE}
        raw_chosen: dict[tuple[str, str], dict[str, str]] = {}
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
            train_only = False
            if field == "citizen_id":
                reference, train_only = authoritative_citizen_id(reference, ledger.get(stt))
                if reference is None: continue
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
            rows.append({"case_id": case_id(source_hash, stt, field), "source_hash": source_hash, "stt": stt, "field": field, "candidate": safe_text(candidate), "score": score, "reference_label": safe_text(reference), "train_only": "1" if train_only else "0", **provenance})
        groups = defaultdict(list)
        for row in rows: groups[row["stt"]].append(row)
        for group in groups.values():
            pinned = any(row["train_only"] == "1" for row in group)
            for row in group: row["train_only"] = "1" if pinned else "0"
        if not rows: fail("no review candidates")
        return rows, ignored
    finally:
        failure = None
        for snapshot in reversed(snapshots):
            try:
                snapshot.verify_unchanged()
            except ValueError as exc:
                failure = failure or exc
            finally:
                snapshot.close()
        if failure is not None: raise failure


def load_candidates(path: Path) -> list[dict[str, str]]:
    rows = read_csv(path, CANDIDATE_FIELDS)
    if not rows: fail("invalid candidate cases")
    seen = set(); hashes: dict[str, set[str]] = defaultdict(set); pins: dict[str, set[str]] = defaultdict(set); provenance = set()
    for row in rows:
        if ledger_text(row["ledger_version"]) != row["ledger_version"]: fail("invalid candidate cases")
        key = (row["stt"], row["field"])
        if (not HEX64.fullmatch(row["source_hash"]) or not row["stt"].strip() or row["field"] not in FIELDS or normalize(row["field"], row["reference_label"]) is None
                or any(not HEX64.fullmatch(row[field]) for field in ("source_inventory_sha256", "workbook_sha256", "ledger_sha256")) or not row["ledger_version"] or row["precedence"] != PRECEDENCE
                or row["train_only"] not in {"0", "1"} or row["case_id"] != case_id(row["source_hash"], row["stt"], row["field"]) or key in seen): fail("invalid candidate cases")
        seen.add(key); hashes[row["stt"]].add(row["source_hash"]); pins[row["stt"]].add(row["train_only"]); provenance.add(tuple(row[field] for field in PROVENANCE_FIELDS))
    if len(provenance) != 1 or any(len(values) != 1 for values in hashes.values()) or any(len(values) != 1 for values in pins.values()): fail("inconsistent candidate person group")
    return rows


def assignments(rows: list[dict[str, str]], seed: bytes) -> list[dict[str, str]]:
    groups: dict[str, list[dict[str, str]]] = defaultdict(list)
    for row in rows: groups[row["stt"]].append(row)
    eligible = {key: value for key, value in groups.items() if any(row["field"] == "citizen_id" and normalize("citizen_id", row["reference_label"]) is not None for row in value)}
    pinned = [key for key, value in eligible.items() if any(row["train_only"] == "1" for row in value)]
    if len(eligible) < 200: fail("requires at least 200 eligible candidate person groups")
    if len(pinned) > 120: fail("too many train-only groups")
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
    args.run = existing_local_path(root, args.run, True); args.manifest_path = existing_local_path(root, args.run / "review_manifest.csv"); args.source_index_path = existing_local_path(root, args.run / "source_index.local.csv"); args.stt_map = existing_local_path(root, args.stt_map); args.ledger = existing_local_path(root, args.ledger); args.predictions = existing_local_path(root, args.predictions)
    if os.name != "nt" and args.ledger.stat().st_mode & 0o077: fail("private ledger permissions are too broad")


def sealed_inputs(args: argparse.Namespace, root: Path, review: bool = False) -> None:
    args.candidates = existing_local_path(root, args.candidates); args.seed = existing_local_path(root, args.seed); args.split = existing_local_path(root, args.split)
    if review: args.review_xlsx = existing_local_path(root, args.review_xlsx)


def seal_split(args: argparse.Namespace) -> None:
    root = local_root(args.local_root); args.candidates = existing_local_path(root, args.candidates); args.seed = existing_local_path(root, args.seed); rows = load_candidates(args.candidates); output = assignments(rows, load_seed(args.seed)); write_csv(root, args.out, SPLIT_FIELDS, output)
    print("sealed cohort=train:120 dev:30 holdout:50")


def atomic_workbook(root: Path, path: Path, book: Workbook) -> None:
    output = io.BytesIO(); book.save(output); atomic_outputs(root, [(path, output.getvalue())])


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
    metadata={"schema":SCHEMA,"partition":"preview","expected_case_digest":expected_digest,**{field:rows[0][field] for field in PROVENANCE_FIELDS}}
    output = io.BytesIO(); workbook(sorted(rows, key=lambda row: row["case_id"]), "preview", metadata).save(output)
    atomic_outputs(root, [(args.out, output.getvalue()), (args.ignored_out, csv_bytes(("reason",), ignored))]); print(f"preview_cases={len(rows)}")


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
    global ensure_encrypted_workspace
    production_preflight = ensure_encrypted_workspace
    ensure_encrypted_workspace = lambda path: path.resolve()
    try:
        temporary = tempfile.TemporaryDirectory()
        root = Path(temporary.name); local = root / "private"; local.mkdir(); local_root(local); source = root / "source"; source.mkdir(); run = local / "run"; run.mkdir()
        expected_repo=repo_root(); previous_cwd=Path.cwd(); os.chdir(root)
        try: assert repo_root()==expected_repo
        finally: os.chdir(previous_cwd)
        index=[]; manifest=[]; mapping=[]; predictions=[]
        for number in range(201):
            doc, stt = f"d{number:03d}", str(number + 1); (source / f"{doc}.pdf").write_bytes(b"%PDF-1.4\n" + doc.encode() + b"\n%%EOF\n"); index.append({"doc_id":doc,"source_path":f"{doc}.pdf"})
            mapping.append({"doc_id":doc,"page":"1","side":"1","stt":stt,"disposition":"INCLUDE"})
            for field, value in (("citizen_id", ""), ("full_name", "sample"), ("birth_day", ""), ("birth_month", ""), ("birth_year", "")):
                manifest.append({"doc_id":doc,"page":"1","side":"1","field":field,"label":""})
                if not (number == 0 and field in {"full_name", "birth_year"}): predictions.append({"doc_id":doc,"page":"1","side":"1","field":field,"pred_text":"=unsafe" if number == 1 and field == "full_name" else value,"normalized_text":"","rec_score":"0.9"})
        manifest.append({"doc_id":"d000","page":"1","side":"2","field":"full_name","label":""}); mapping.append({"doc_id":"d000","page":"1","side":"2","stt":"","disposition":"EXCLUDE_LAYOUT"})
        def csv_file(path, fields, rows):
            with path.open("w", encoding="utf-8", newline="") as handle: writer=csv.DictWriter(handle,fieldnames=fields); writer.writeheader(); writer.writerows(rows)
        csv_file(run/"source_index.local.csv",("doc_id","source_path"),index); csv_file(run/"review_manifest.csv",("doc_id","page","side","field","label"),manifest); csv_file(local/"map.csv",("doc_id","page","side","stt","disposition"),mapping); csv_file(local/"pred.csv",("doc_id","page","side","field","pred_text","normalized_text","rec_score"),predictions)
        official_root=root/"official-source"; official_root.mkdir(); official=official_root/"official.xlsx"; book=Workbook(); sheet=book.active; sheet.title="1.Thông tin chung"
        for number in range(201): sheet.cell(number+8,1).value=str(number+1); sheet.cell(number+8,2).value="" if number < 8 else f"999999999{number:03d}" if number < 16 else f"000000000{number:03d}"; sheet.cell(number+8,5).value="01/01/2000"; sheet.cell(number+8,6).value="Sample"
        book.save(official); official_hash=sha256_file(official); assert len(official_rows(official)) == 201 and sha256_file(official)==official_hash
        ledger_rows=[]
        for number in range(16):
            resolved=f"000000000{number:03d}"; ledger_rows.append({"ledger_version":"1","opaque_ref":hashlib.sha256(f"stt:{number+1}".encode()).hexdigest(),"stt":str(number+1),"reason_category":"blank" if number < 8 else "conflict","workbook_snapshot_sha256":official_hash,"scan_reader_1":f"reader-a-{number}","scan_value_1":resolved,"scan_reader_2":f"reader-b-{number}","scan_value_2":resolved,"official_record_owner":f"owner-{number}","owner_confirmed_value":resolved,"resolved_citizen_id":resolved,"approval_state":"APPROVED","approved_at_utc":"2026-01-01T00:00:00Z","out_of_band_confirmed":"1"})
        ledger_path=local/"ledger.csv"; csv_file(ledger_path,LEDGER_FIELDS,ledger_rows); ledger_path.chmod(0o600)
        for path in source.iterdir(): path.chmod(0o444)
        source.chmod(0o555); official.chmod(0o444); official_root.chmod(0o555)
        args=argparse.Namespace(run=run,stt_map=local/"map.csv",ledger=ledger_path,official_root=official_root,official_xlsx=official,source_root=source,predictions=local/"pred.csv")
        failed_output, failed_ignored = local/"preflight-output.csv", local/"preflight-ignored.csv"
        failed = subprocess.run([sys.executable, os.fspath(Path(__file__).resolve()), "candidates", "--local-root", os.fspath(local), "--run", os.fspath(run), "--stt-map", os.fspath(local/"map.csv"), "--ledger", os.fspath(ledger_path), "--official-root", os.fspath(official_root), "--official-xlsx", os.fspath(official), "--source-root", os.fspath(source), "--predictions", os.fspath(local/"pred.csv"), "--out", os.fspath(failed_output), "--ignored-out", os.fspath(failed_ignored)], capture_output=True, text=True, env={**os.environ, "PATH": ""})
        assert failed.returncode == 2 and failed.stdout == "error: workspace encryption proof failed\n" and not failed.stderr and str(root) not in failed.stdout and not failed_output.exists() and not failed_ignored.exists() and not any(local.glob(".ocr-*"))
        rows, ignored=build_candidates(args); assert len(rows)==603; assert len(ignored)==1; assert any(not row["candidate"] for row in rows); assert any(row["candidate"].startswith("\u200b=") for row in rows); assert {row["stt"] for row in rows if row["train_only"]=="1"} == {str(value) for value in range(9,17)}; assert len({tuple(row[field] for field in PROVENANCE_FIELDS) for row in rows})==1
        def ledger_file(name, change):
            values=[dict(row) for row in ledger_rows]; change(values); path=local/name; csv_file(path,LEDGER_FIELDS,values); path.chmod(0o600); return path
        for bad_ledger in (
            ledger_file("role-collision.csv",lambda values: values[0].__setitem__("scan_reader_2",values[0]["scan_reader_1"])),
            ledger_file("stale-workbook.csv",lambda values: values[0].__setitem__("workbook_snapshot_sha256","f"*64)),
            ledger_file("wrong-reason.csv",lambda values: values[0].__setitem__("reason_category","conflict")),
            ledger_file("invalid-resolution.csv",lambda values: values[0].__setitem__("resolved_citizen_id","invalid")),
            ledger_file("formula-ledger.csv",lambda values: values[0].__setitem__("scan_reader_1","=cmd")),
            ledger_file("mixed-version.csv",lambda values: values[0].__setitem__("ledger_version","2")),
        ):
            try: build_candidates(argparse.Namespace(**{**vars(args),"ledger":bad_ledger})); assert False
            except ValueError: pass
        incomplete=ledger_file("incomplete.csv",lambda values: values[0].update({"approval_state":"INCOMPLETE","resolved_citizen_id":"","approved_at_utc":"","out_of_band_confirmed":"0"})); incomplete_rows,_=build_candidates(argparse.Namespace(**{**vars(args),"ledger":incomplete})); assert not any(row["stt"]=="1" and row["field"]=="citizen_id" for row in incomplete_rows)
        duplicate_mapping=[dict(row) for row in mapping]; duplicate_mapping[-1]={"doc_id":"d000","page":"1","side":"2","stt":"1","disposition":"INCLUDE"}; csv_file(local/"duplicate-map.csv",("doc_id","page","side","stt","disposition"),duplicate_mapping)
        try: build_candidates(argparse.Namespace(**{**vars(args),"stt_map":local/"duplicate-map.csv"})); assert False
        except ValueError: pass
        alternate_source=root/"alternate-source"; alternate_source.mkdir(); (alternate_source/"a.pdf").write_bytes(b"%PDF-1.4\na\n%%EOF\n"); (alternate_source/"b.pdf").write_bytes(b"%PDF-1.4\nb\n%%EOF\n")
        alternate_run=root/"alternate-run"; alternate_run.mkdir(); csv_file(alternate_run/"source_index.local.csv",("doc_id","source_path"),[{"doc_id":"a","source_path":"a.pdf"},{"doc_id":"b","source_path":"b.pdf"}]); csv_file(alternate_run/"review_manifest.csv",("doc_id","page","side","field","label"),[{"doc_id":"a","page":"1","side":"1","field":"citizen_id","label":"000000000000"},{"doc_id":"b","page":"1","side":"1","field":"citizen_id","label":"000000000000"}]); csv_file(root/"alternate-map.csv",("doc_id","page","side","stt","disposition"),[{"doc_id":"a","page":"1","side":"1","stt":"1","disposition":"INCLUDE"},{"doc_id":"b","page":"1","side":"1","stt":"1","disposition":"INCLUDE"}]); csv_file(root/"alternate-pred.csv",("doc_id","page","side","field","pred_text"),[{"doc_id":"a","page":"1","side":"1","field":"citizen_id","pred_text":""},{"doc_id":"b","page":"1","side":"1","field":"citizen_id","pred_text":""}])
        for path in alternate_source.iterdir(): path.chmod(0o444)
        alternate_source.chmod(0o555)
        alternate_rows, alternate_ignored=build_candidates(argparse.Namespace(run=alternate_run,stt_map=root/"alternate-map.csv",ledger=ledger_path,official_root=official_root,official_xlsx=official,source_root=alternate_source,predictions=root/"alternate-pred.csv")); assert len(alternate_rows)==1 and len(alternate_ignored)==1
        csv_file(root/"ambiguous-map.csv",("doc_id","page","side","stt","disposition"),[{"doc_id":"a","page":"1","side":"1","stt":"1","disposition":"INCLUDE"},{"doc_id":"a","page":"1","side":"2","stt":"2","disposition":"INCLUDE"}]); csv_file(alternate_run/"review_manifest.csv",("doc_id","page","side","field","label"),[{"doc_id":"a","page":"1","side":"1","field":"citizen_id","label":""},{"doc_id":"a","page":"1","side":"2","field":"citizen_id","label":""}])
        try: build_candidates(argparse.Namespace(run=alternate_run,stt_map=root/"ambiguous-map.csv",ledger=ledger_path,official_root=official_root,official_xlsx=official,source_root=alternate_source,predictions=root/"alternate-pred.csv")); assert False
        except ValueError: pass
        candidates_path=local/"candidates.csv"; write_csv(local,candidates_path,CANDIDATE_FIELDS,rows); assert local.stat().st_mode & 0o777 == 0o700 and candidates_path.stat().st_mode & 0o777 == 0o600 and any(row["candidate"].startswith("\u200b=") for row in read_csv(candidates_path,CANDIDATE_FIELDS))
        first, raced = local/"atomic-first.csv", local/"atomic-raced.csv"; original_link = os.link
        def second_publish_race(source, destination):
            if Path(destination) == raced: raced.write_bytes(b"pre-existing")
            return original_link(source, destination)
        os.link = second_publish_race
        try:
            try: atomic_outputs(local, [(first, b"first"), (raced, b"second")]); assert False
            except ValueError: pass
        finally: os.link = original_link
        assert not first.exists() and raced.read_bytes() == b"pre-existing" and not any(local.glob(".ocr-*")); raced.unlink()
        output_target = root/"output-target.csv"; output_target.write_bytes(b"preserve"); output_link = local/"output-link.csv"; output_link.symlink_to(output_target)
        try: write_csv(local, output_link, ("value",), [{"value":"new"}]); assert False
        except ValueError: pass
        assert output_target.read_bytes() == b"preserve" and output_link.is_symlink()
        try: local_path(local, root/"escape.csv"); assert False
        except ValueError: pass
        for invalid_path in (official, local/"missing.csv"):
            try: existing_local_path(local, invalid_path); assert False
            except ValueError: pass
        symlink=local/"linked.csv"; symlink.symlink_to(official)
        try: existing_local_path(local, symlink); assert False
        except ValueError: pass
        symlink_run=local/"symlink-run"; symlink_run.mkdir(); (symlink_run/"review_manifest.csv").symlink_to(alternate_run/"review_manifest.csv"); csv_file(symlink_run/"source_index.local.csv",("doc_id","source_path"),[])
        try: candidate_inputs(argparse.Namespace(run=symlink_run,stt_map=local/"map.csv",ledger=ledger_path,predictions=local/"pred.csv"),local); assert False
        except ValueError: pass
        for changed in (lambda values: values.__setitem__(0,{**values[0],"case_id":"0"*64}), lambda values: values.append(dict(values[0])), lambda values: values.__setitem__(1,{**values[1],"source_hash":"f"*64,"case_id":case_id("f"*64,values[1]["stt"],values[1]["field"])}), lambda values: values.__setitem__(0,{**values[0],"ledger_sha256":"f"*64})):
            bad_rows=[dict(row) for row in rows]; changed(bad_rows); bad_candidates=local/f"bad-candidates-{len(list(local.glob('bad-candidates-*')))}.csv"; write_csv(local,bad_candidates,CANDIDATE_FIELDS,bad_rows)
            try: load_candidates(bad_candidates); assert False
            except ValueError: pass
        seed=local/"seed"; seed.write_bytes(b"seed")
        too_many=[{**row,"train_only":"1" if int(row["stt"])<=121 else row["train_only"]} for row in rows]
        try: assignments(too_many,load_seed(seed)); assert False
        except ValueError: pass
        split_a,split_b=local/"a.csv",local/"b.csv"; seal_split(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,out=split_a)); seal_split(argparse.Namespace(local_root=local,candidates=candidates_path,seed=seed,out=split_b)); assert split_a.read_bytes()==split_b.read_bytes()
        split=read_csv(split_a,SPLIT_FIELDS); assert sum(row["partition"]=="train" for row in split)==360 and all(row["partition"]=="train" for row in split if 9<=int(row["stt"])<=16)
        changed_ledger=ledger_file("changed-ledger.csv",lambda values: values[0].__setitem__("approved_at_utc","2026-01-02T00:00:00Z")); changed_rows,_=build_candidates(argparse.Namespace(**{**vars(args),"ledger":changed_ledger})); assert changed_rows[0]["ledger_sha256"] != rows[0]["ledger_sha256"]
        try: load_split(split_a,changed_rows,load_seed(seed)); assert False
        except ValueError: pass
        mapping_index=stt_map(local/"map.csv"); hash_index={row["doc_id"]:sha256_file(source/row["source_path"]) for row in index}; grouped=defaultdict(set)
        for key,(stt,disposition) in mapping_index.items():
            if disposition=="INCLUDE": grouped[stt].add(hash_index[key[0]])
        inventory_before=source_inventory_sha256(hash_index,mapping_index,grouped); altered_mapping=dict(mapping_index); altered_mapping[("d000","1","2")]=( "", "EXCLUDE_LAYOUT_V2"); assert source_inventory_sha256(hash_index,altered_mapping,grouped)!=inventory_before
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
    finally:
        temporary.cleanup()
        ensure_encrypted_workspace = production_preflight
    print("self-test passed")


def parse_args() -> argparse.Namespace:
    parser=argparse.ArgumentParser(description="Local OCR review benchmark"); parser.add_argument("--self-test",action="store_true"); commands=parser.add_subparsers(dest="command")
    def common(p): p.add_argument("--local-root",type=Path,required=True)
    p=commands.add_parser("candidates"); common(p); p.add_argument("--run",type=Path,required=True); p.add_argument("--stt-map",type=Path,required=True); p.add_argument("--ledger",type=Path,required=True); p.add_argument("--official-root",type=Path,required=True); p.add_argument("--official-xlsx",type=Path,required=True); p.add_argument("--source-root",type=Path,required=True); p.add_argument("--predictions",type=Path,required=True); p.add_argument("--out",type=Path,required=True); p.add_argument("--ignored-out",type=Path,required=True)
    p=commands.add_parser("seal-split"); common(p); p.add_argument("--candidates",type=Path,required=True); p.add_argument("--seed",type=Path,required=True); p.add_argument("--out",type=Path,required=True)
    p=commands.add_parser("review-xlsx"); common(p); p.add_argument("--candidates",type=Path,required=True); p.add_argument("--seed",type=Path,required=True); p.add_argument("--split",type=Path,required=True); p.add_argument("--partition",choices=PARTITIONS,required=True); p.add_argument("--out",type=Path,required=True)
    p=commands.add_parser("preview-xlsx"); common(p); p.add_argument("--run",type=Path,required=True); p.add_argument("--stt-map",type=Path,required=True); p.add_argument("--ledger",type=Path,required=True); p.add_argument("--official-root",type=Path,required=True); p.add_argument("--official-xlsx",type=Path,required=True); p.add_argument("--source-root",type=Path,required=True); p.add_argument("--predictions",type=Path,required=True); p.add_argument("--out",type=Path,required=True); p.add_argument("--ignored-out",type=Path,required=True)
    p=commands.add_parser("evaluate"); common(p); p.add_argument("--candidates",type=Path,required=True); p.add_argument("--seed",type=Path,required=True); p.add_argument("--split",type=Path,required=True); p.add_argument("--review-xlsx",type=Path,required=True); p.add_argument("--partition",choices=PARTITIONS,default="holdout"); p.add_argument("--out",type=Path,required=True)
    return parser.parse_args()


def main() -> None:
    args=parse_args()
    if args.self_test: self_test(); return
    if not args.command: fail("choose a command")
    if args.command=="candidates":
        root=local_root(args.local_root); candidate_inputs(args,root); preflight(root,args.out,args.ignored_out); rows,ignored=build_candidates(args); atomic_outputs(root,[(args.out,csv_bytes(CANDIDATE_FIELDS,rows)),(args.ignored_out,csv_bytes(("reason",),ignored))]); print(f"candidates={len(rows)}")
    else: {"seal-split":seal_split,"review-xlsx":review_xlsx,"preview-xlsx":preview_xlsx,"evaluate":evaluate}[args.command](args)


def error_message(exc: Exception) -> str:
    if isinstance(exc, OSError): return "operating system error"
    message = str(exc)
    return message if "/" not in message and "\\" not in message else "operation failed"


if __name__=="__main__":
    try: main()
    except (ValueError,OSError,RuntimeError) as exc: print(f"error: {error_message(exc)}"); raise SystemExit(2)
