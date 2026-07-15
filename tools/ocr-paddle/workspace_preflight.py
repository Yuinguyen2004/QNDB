from __future__ import annotations

import json
import os
import platform
import subprocess
import tempfile
from collections.abc import Callable
from pathlib import Path


class WorkspacePreflightError(ValueError):
    pass


Runner = Callable[[list[str]], subprocess.CompletedProcess[str]]
SysfsReader = Callable[[Path], str]


def _run(command: list[str]) -> subprocess.CompletedProcess[str]:
    return subprocess.run(command, check=False, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)


def _output(command: list[str], runner: Runner) -> object:
    try:
        completed = runner(command)
        if completed.returncode != 0:
            raise WorkspacePreflightError("workspace encryption proof failed")
        return json.loads(completed.stdout)
    except (OSError, TypeError, json.JSONDecodeError) as exc:
        raise WorkspacePreflightError("workspace encryption proof failed") from exc


def _read_sysfs(path: Path) -> str:
    return path.read_text(encoding="ascii")


def _luks_uuid(device: dict[str, object], read_sysfs: SysfsReader) -> bool:
    kname = device.get("kname")
    if not isinstance(kname, str) or not kname.startswith("dm-") or not kname[3:].isdigit():
        return False
    try:
        uuid = read_sysfs(Path("/sys/class/block") / kname / "dm" / "uuid")
    except (OSError, TypeError, ValueError):
        return False
    return isinstance(uuid, str) and uuid.startswith(("CRYPT-LUKS1-", "CRYPT-LUKS2-"))


def _linux_encrypted(root: Path, runner: Runner, read_sysfs: SysfsReader) -> bool:
    mount = _output(["findmnt", "--json", "--target", os.fspath(root), "--output", "SOURCE"], runner)
    filesystems = mount.get("filesystems") if isinstance(mount, dict) else None
    if not isinstance(filesystems, list) or len(filesystems) != 1 or not isinstance(filesystems[0], dict):
        return False
    source = filesystems[0].get("source")
    if not isinstance(source, str) or not source.startswith("/dev/"):
        return False

    disks = _output(["lsblk", "--json", "--output", "NAME,KNAME,PATH,TYPE,PKNAME"], runner)
    devices = disks.get("blockdevices") if isinstance(disks, dict) else None
    if not isinstance(devices, list):
        return False
    flat: list[dict[str, object]] = []

    def visit(device: object) -> None:
        if isinstance(device, dict):
            flat.append(device)
            for child in device.get("children", []):
                visit(child)

    for device in devices:
        visit(device)
    by_identifier: dict[str, list[dict[str, object]]] = {}
    for device in flat:
        for identifier in (device.get("name"), device.get("kname")):
            if isinstance(identifier, str):
                by_identifier.setdefault(identifier, []).append(device)
    current = [device for device in flat if device.get("path") == source]
    if not current:
        current = by_identifier.get(Path(source).name, [])

    def backed_by_luks(device: dict[str, object], seen: set[int]) -> bool:
        identity = id(device)
        if identity in seen:
            return False
        if device.get("type") == "crypt":
            return _luks_uuid(device, read_sysfs)
        parent = device.get("pkname")
        parents = by_identifier.get(parent, []) if isinstance(parent, str) and parent else []
        return bool(parents) and all(backed_by_luks(candidate, seen | {identity}) for candidate in parents)

    return bool(current) and all(backed_by_luks(device, set()) for device in current)


def _windows_encrypted(drive: str, runner: Runner) -> bool:
    if not drive:
        return False
    command = "$ErrorActionPreference='Stop'; Get-BitLockerVolume -MountPoint '" + drive.replace("'", "''") + "' | Select-Object VolumeStatus,ProtectionStatus | ConvertTo-Json -Compress"
    result = _output(["powershell.exe", "-NoProfile", "-NonInteractive", "-Command", command], runner)
    volumes = result if isinstance(result, list) else [result]
    return len(volumes) == 1 and isinstance(volumes[0], dict) and str(volumes[0].get("VolumeStatus", "")).casefold() in {"fullyencrypted", "1"} and str(volumes[0].get("ProtectionStatus", "")).casefold() in {"on", "1"}


def _preflight_workspace(root: Path, system: str, runner: Runner, read_sysfs: SysfsReader = _read_sysfs) -> Path:
    absolute = root.absolute()
    if not absolute.exists() or not absolute.is_dir() or any(path.is_symlink() for path in (absolute, *absolute.parents)):
        raise WorkspacePreflightError("workspace preflight requires an existing non-symlink directory")
    resolved = absolute.resolve(strict=True)
    encrypted = _linux_encrypted(resolved, runner, read_sysfs) if system == "Linux" else _windows_encrypted(resolved.drive, runner) if system == "Windows" else False
    if not encrypted:
        raise WorkspacePreflightError("workspace encryption proof failed")
    return resolved


def ensure_encrypted_workspace(root: Path) -> Path:
    return _preflight_workspace(root, platform.system(), _run)


def _self_test() -> None:
    def runner(outputs: list[str]) -> Runner:
        return lambda command: subprocess.CompletedProcess(command, 0, outputs.pop(0), "")

    mount = '{"filesystems":[{"source":"/dev/mapper/secure"}]}'
    crypt = '{"blockdevices":[{"name":"secure","kname":"dm-0","path":"/dev/mapper/secure","type":"crypt","pkname":"sda2"},{"name":"sda2","path":"/dev/sda2","type":"part"}]}'
    plain = '{"blockdevices":[{"name":"sda2","path":"/dev/sda2","type":"part"}]}'
    lvm = '{"blockdevices":[{"name":"vg-root","kname":"dm-1","path":"/dev/mapper/vg-root","type":"lvm","pkname":"dm-0"},{"name":"luks-data","kname":"dm-0","path":"/dev/mapper/luks-data","type":"crypt","pkname":"sda2"}]}'
    multipath = '{"blockdevices":[{"name":"vg-root","kname":"dm-1","path":"/dev/mapper/vg-root","type":"lvm","pkname":"dm-0"},{"name":"vg-root","kname":"dm-1","path":"/dev/mapper/vg-root","type":"lvm","pkname":"dm-2"},{"name":"luks-data","kname":"dm-0","path":"/dev/mapper/luks-data","type":"crypt","pkname":"sda2"},{"name":"plain-data","kname":"dm-2","path":"/dev/mapper/plain-data","type":"crypt","pkname":"sda3"}]}'
    all_luks_multipath = multipath.replace('"plain-data"', '"luks-backup"')
    with tempfile.TemporaryDirectory() as temporary:
        root = Path(temporary)

        def missing_sysfs(path: Path) -> str:
            raise FileNotFoundError(path)

        def unreadable_sysfs(path: Path) -> str:
            raise OSError("unreadable")

        assert _preflight_workspace(root, "Linux", runner([mount, crypt]), lambda path: "CRYPT-LUKS1-test" if path == Path("/sys/class/block/dm-0/dm/uuid") else "") == root.resolve()
        assert _preflight_workspace(root, "Linux", runner([mount.replace("secure", "vg-root"), lvm]), lambda path: "CRYPT-LUKS2-test" if path == Path("/sys/class/block/dm-0/dm/uuid") else "") == root.resolve()
        assert not _linux_encrypted(root, runner([mount.replace("secure", "vg-root"), multipath]), lambda path: "CRYPT-LUKS2-test" if path == Path("/sys/class/block/dm-0/dm/uuid") else "CRYPT-PLAIN-test")
        assert _linux_encrypted(root, runner([mount.replace("secure", "vg-root"), all_luks_multipath]), lambda path: "CRYPT-LUKS2-test" if path == Path("/sys/class/block/dm-0/dm/uuid") else "CRYPT-LUKS1-test")
        for uuid in ("CRYPT-PLAIN-test", "", "LUKS2-test"):
            try:
                _preflight_workspace(root, "Linux", runner([mount, crypt]), lambda path, uuid=uuid: uuid)
                assert False
            except WorkspacePreflightError as exc:
                assert str(exc) == "workspace encryption proof failed"
                assert os.fspath(root) not in str(exc)
        for read_sysfs in (missing_sysfs, unreadable_sysfs):
            try:
                _preflight_workspace(root, "Linux", runner([mount, crypt]), read_sysfs)
                assert False
            except WorkspacePreflightError as exc:
                assert str(exc) == "workspace encryption proof failed"
        malformed = crypt.replace('"dm-0"', '"../dm-0"')
        try:
            _preflight_workspace(root, "Linux", runner([mount, malformed]), lambda path: "CRYPT-LUKS2-test")
            assert False
        except WorkspacePreflightError:
            pass
        for system, outputs in (("Linux", [mount.replace("secure", "sda2"), plain]), ("Darwin", []), ("Linux", ["not-json"])):
            try:
                _preflight_workspace(root, system, runner(outputs))
                assert False
            except WorkspacePreflightError:
                pass
        assert _windows_encrypted("C:", runner(['{"VolumeStatus":"FullyEncrypted","ProtectionStatus":"On"}']))
        assert _windows_encrypted("C:", runner(['{"VolumeStatus":1,"ProtectionStatus":1}']))
        assert not _windows_encrypted("C:", runner(['{"VolumeStatus":"FullyEncrypted","ProtectionStatus":"Off"}']))
        assert not _windows_encrypted("C:", runner(['{"VolumeStatus":1,"ProtectionStatus":0}']))
        assert not _windows_encrypted("C:", runner(['[{"VolumeStatus":"FullyEncrypted","ProtectionStatus":"On"},{"VolumeStatus":"FullyEncrypted","ProtectionStatus":"Off"}]']))
        assert not _windows_encrypted("C:", runner(['[]']))
        target = root / "must-not-exist"
        try:
            _preflight_workspace(target, "Linux", runner([]))
            assert False
        except WorkspacePreflightError as exc:
            assert os.fspath(target) not in str(exc)
        assert not target.exists()
        try:
            _preflight_workspace(root, "Linux", lambda command: subprocess.CompletedProcess(command, 1, "", ""))
            assert False
        except WorkspacePreflightError:
            pass

        def lsblk_failure(command: list[str]) -> subprocess.CompletedProcess[str]:
            return subprocess.CompletedProcess(command, 0 if command[0] == "findmnt" else 1, mount if command[0] == "findmnt" else "", "")

        try:
            _preflight_workspace(root, "Linux", lsblk_failure)
            assert False
        except WorkspacePreflightError:
            pass
    print("workspace preflight self-test passed")


if __name__ == "__main__":
    _self_test()
