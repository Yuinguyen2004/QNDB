from __future__ import annotations

import hashlib
import os
import stat
import tempfile
import zipfile
from dataclasses import dataclass
from pathlib import Path, PurePosixPath


class ControlledOriginalError(ValueError):
    pass


@dataclass(frozen=True)
class _Entry:
    path: Path
    relative: str
    sha256: str
    size: int
    identity: tuple[int, int, int, int, int]
    descriptor: int


@dataclass
class ControlledOriginals:
    root: Path
    kind: str
    entries: tuple[_Entry, ...]
    inventory_sha256: str
    discovery_limit: int | None = None
    closed: bool = False

    @property
    def paths(self) -> tuple[Path, ...]:
        return tuple(entry.path for entry in self.entries)

    def sha256_for(self, path: Path) -> str:
        lexical = Path(os.path.abspath(path))
        for entry in self.entries:
            if entry.path == lexical:
                return entry.sha256
        raise ControlledOriginalError("source is absent from controlled inventory")

    def open_read(self, path: Path):
        if self.closed:
            raise ControlledOriginalError("controlled source inventory is closed")
        lexical = Path(os.path.abspath(path))
        for entry in self.entries:
            if entry.path == lexical:
                os.lseek(entry.descriptor, 0, os.SEEK_SET)
                return os.fdopen(os.dup(entry.descriptor), "rb")
        raise ControlledOriginalError("source is absent from controlled inventory")

    def verify_unchanged(self) -> None:
        if self.closed:
            raise ControlledOriginalError("controlled source inventory is closed")
        paths = _discover_pdf_paths(self.root, self.discovery_limit) if self.discovery_limit is not None else list(self.paths)
        current = inspect_controlled_originals(self.root, paths, self.kind)
        try:
            if current.inventory_sha256 != self.inventory_sha256 or tuple(entry.identity for entry in current.entries) != tuple(entry.identity for entry in self.entries):
                raise ControlledOriginalError("controlled original changed while reading")
        finally:
            current.close()

    def close(self) -> None:
        if self.closed:
            return
        for entry in self.entries:
            os.close(entry.descriptor)
        self.closed = True


def _writable(path: Path) -> bool:
    try:
        return os.access(path, os.W_OK, effective_ids=True)
    except (NotImplementedError, TypeError):
        return os.access(path, os.W_OK)


def _approved_root(root: Path) -> Path:
    lexical = Path(os.path.abspath(root))
    try:
        if any(path.is_symlink() for path in (lexical, *lexical.parents)):
            raise ControlledOriginalError("controlled source path contains symlink")
        resolved = lexical.resolve(strict=True)
        mode = resolved.stat().st_mode
    except OSError as exc:
        raise ControlledOriginalError("controlled source root is unavailable") from exc
    if lexical != resolved or not stat.S_ISDIR(mode) or mode & 0o222 or _writable(resolved):
        raise ControlledOriginalError("controlled source root is not read-only")
    return resolved


def _validate_signature(handle, kind: str, size: int) -> None:
    if kind == "pdf":
        head = handle.read(min(size, 1024))
        handle.seek(max(0, size - 1024))
        tail = handle.read(1024)
        if b"%PDF-" not in head or b"%%EOF" not in tail:
            raise ControlledOriginalError("controlled source type validation failed")
    elif kind == "xlsx":
        handle.seek(0)
        try:
            with zipfile.ZipFile(handle) as archive:
                names = archive.namelist()
                required = {"[Content_Types].xml", "_rels/.rels", "xl/workbook.xml"}
                if len(names) != len(set(names)) or not required.issubset(names):
                    raise ControlledOriginalError("controlled source type validation failed")
                for name in names:
                    path = PurePosixPath(name)
                    if name.startswith("/") or "\\" in name or ".." in path.parts:
                        raise ControlledOriginalError("controlled source type validation failed")
        except (OSError, zipfile.BadZipFile) as exc:
            raise ControlledOriginalError("controlled source type validation failed") from exc
    else:
        raise ControlledOriginalError("unsupported controlled source type")


def _entry(root: Path, path: Path, kind: str) -> _Entry:
    lexical = Path(os.path.abspath(path if path.is_absolute() else root / path))
    if not lexical.is_relative_to(root):
        raise ControlledOriginalError("controlled source path escapes approved root")
    current = lexical
    while current != root:
        if os.path.lexists(current) and current.is_symlink():
            raise ControlledOriginalError("controlled source path contains symlink")
        current = current.parent
    try:
        resolved = lexical.resolve(strict=True)
        metadata = resolved.stat(follow_symlinks=False)
    except OSError as exc:
        raise ControlledOriginalError("controlled source is unavailable") from exc
    if lexical != resolved or not stat.S_ISREG(metadata.st_mode) or metadata.st_mode & 0o222 or _writable(resolved):
        raise ControlledOriginalError("controlled source is not a read-only regular file")
    current = resolved.parent
    while True:
        directory_mode = current.stat().st_mode
        if directory_mode & 0o222 or _writable(current):
            raise ControlledOriginalError("controlled source directory is not read-only")
        if current == root:
            break
        current = current.parent

    flags = os.O_RDONLY | getattr(os, "O_CLOEXEC", 0) | getattr(os, "O_NOFOLLOW", 0)
    descriptor = -1
    try:
        descriptor = os.open(resolved, flags)
        with os.fdopen(os.dup(descriptor), "rb") as handle:
            opened = os.fstat(handle.fileno())
            if not stat.S_ISREG(opened.st_mode) or (opened.st_dev, opened.st_ino) != (metadata.st_dev, metadata.st_ino):
                raise ControlledOriginalError("controlled source identity changed")
            _validate_signature(handle, kind, opened.st_size)
            handle.seek(0)
            digest = hashlib.sha256()
            for chunk in iter(lambda: handle.read(1024 * 1024), b""):
                digest.update(chunk)
    except ControlledOriginalError:
        if descriptor >= 0:
            os.close(descriptor)
        raise
    except OSError as exc:
        if descriptor >= 0:
            os.close(descriptor)
        raise ControlledOriginalError("controlled source read failed") from exc
    identity = (opened.st_dev, opened.st_ino, opened.st_size, opened.st_mtime_ns, opened.st_ctime_ns)
    return _Entry(resolved, resolved.relative_to(root).as_posix(), digest.hexdigest(), opened.st_size, identity, descriptor)


def inspect_controlled_originals(approved_root: Path, paths: list[Path] | tuple[Path, ...], kind: str) -> ControlledOriginals:
    root = _approved_root(approved_root)
    opened: list[_Entry] = []
    try:
        opened.extend(_entry(root, path, kind) for path in paths)
    except Exception:
        for entry in opened:
            os.close(entry.descriptor)
        raise
    entries = tuple(sorted(opened, key=lambda entry: entry.relative))
    if len({entry.path for entry in entries}) != len(entries):
        for entry in entries:
            os.close(entry.descriptor)
        raise ControlledOriginalError("duplicate controlled source path")
    digest = hashlib.sha256(b"controlled-original-v1\n")
    for entry in entries:
        digest.update(entry.relative.encode("utf-8"))
        digest.update(b"\0" + kind.encode("ascii") + b"\0" + str(entry.size).encode("ascii") + b"\0" + entry.sha256.encode("ascii") + b"\n")
    return ControlledOriginals(root, kind, entries, digest.hexdigest())


def _discover_pdf_paths(root: Path, limit: int) -> list[Path]:
    paths: list[Path] = []
    for current, directories, files in os.walk(root, followlinks=False):
        directories.sort()
        files.sort()
        current_path = Path(current)
        if any((current_path / name).is_symlink() for name in directories):
            raise ControlledOriginalError("controlled source path contains symlink")
        paths.extend(current_path / name for name in files if name.casefold().endswith(".pdf"))
    if limit:
        paths = paths[:limit]
    return paths


def discover_controlled_pdfs(approved_root: Path, limit: int) -> ControlledOriginals:
    root = _approved_root(approved_root)
    snapshot = inspect_controlled_originals(root, _discover_pdf_paths(root, limit), "pdf")
    return ControlledOriginals(snapshot.root, snapshot.kind, snapshot.entries, snapshot.inventory_sha256, limit)


def _self_test() -> None:
    with tempfile.TemporaryDirectory() as temporary:
        base = Path(temporary)
        source = base / "source"
        source.mkdir()
        pdf = source / "sample.pdf"
        pdf.write_bytes(b"%PDF-1.4\nsynthetic\n%%EOF\n")
        workbook = source / "official.xlsx"
        with zipfile.ZipFile(workbook, "w") as archive:
            for name in ("[Content_Types].xml", "_rels/.rels", "xl/workbook.xml"):
                archive.writestr(name, "<xml/>")
        original_pdf = pdf.read_bytes()
        pdf.chmod(0o444)
        workbook.chmod(0o444)
        source.chmod(0o555)

        pdfs = inspect_controlled_originals(source, [pdf], "pdf")
        discovered = discover_controlled_pdfs(source, 0)
        xlsx = inspect_controlled_originals(source, [workbook], "xlsx")
        assert pdfs.paths == (pdf.resolve(),) and len(pdfs.inventory_sha256) == 64
        assert len(xlsx.inventory_sha256) == 64 and pdf.read_bytes() == original_pdf
        pdfs.verify_unchanged()
        discovered.verify_unchanged()
        xlsx.verify_unchanged()

        if os.name != "nt":
            moved = base / "source-original"
            source.rename(moved)
            source.mkdir()
            replacement = source / "sample.pdf"
            replacement.write_bytes(b"%PDF-1.4\nattacker\n%%EOF\n")
            replacement.chmod(0o444)
            source.chmod(0o555)
            with pdfs.open_read(pdf) as handle:
                assert handle.read() == original_pdf
            source.chmod(0o755)
            replacement.unlink()
            source.rmdir()
            moved.rename(source)
            pdfs.verify_unchanged()

        source.chmod(0o755)
        added = source / "added.pdf"
        added.write_bytes(b"%PDF-1.4\nadded\n%%EOF\n")
        added.chmod(0o444)
        source.chmod(0o555)
        try:
            discovered.verify_unchanged()
            assert False
        except ControlledOriginalError:
            pass
        source.chmod(0o755)
        added.unlink()
        pdf.chmod(0o644)
        pdf.write_bytes(b"%PDF-1.4\nchanged\n%%EOF\n")
        pdf.chmod(0o444)
        source.chmod(0o555)
        try:
            pdfs.verify_unchanged()
            assert False
        except ControlledOriginalError:
            pass

        source.chmod(0o755)
        bad = source / "bad.pdf"
        bad.write_bytes(b"not a pdf")
        bad.chmod(0o444)
        link = source / "linked.pdf"
        link.symlink_to(pdf)
        source.chmod(0o555)
        for path in (bad, link, base / "outside.pdf"):
            try:
                inspect_controlled_originals(source, [path], "pdf")
                assert False
            except ControlledOriginalError:
                pass
        source.chmod(0o755)
        bad.chmod(0o644)
        try:
            inspect_controlled_originals(source, [bad], "pdf")
            assert False
        except ControlledOriginalError:
            pass
        pdfs.close()
        discovered.close()
        xlsx.close()
    print("controlled original preflight self-test passed")


if __name__ == "__main__":
    _self_test()
