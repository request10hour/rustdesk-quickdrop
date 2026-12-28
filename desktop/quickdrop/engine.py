"""One authorized file-only RustDesk session per batch."""
import contextlib
import errno
import json
import os
import shutil
import sys
import tempfile
import time
from pathlib import Path, PureWindowsPath, PurePosixPath
from . import Cancelled, reject, tr
from .peers import split_label
from .paths import Item, parse, parse_many, vacant, verify_siblings, name_key

CHANGED = "파일이 변경되었습니다. 다시 확인하세요."
FOLDER = "폴더를 열 수 없습니다. 경로와 권한을 확인하세요."
DISCONNECTED = "연결이 끊어졌습니다."
TIMEOUT = "연결 시간이 초과되었습니다."
DENIED = "파일 전송 권한이 없습니다."
FAILED = "파일 전송에 실패했습니다."


def publish(temp, dst):
    """Publish with exclusive creation. Never replace the user's existing file."""
    try:
        os.link(temp, dst)
        return
    except FileExistsError:
        reject("이미 있습니다 · {0}", dst.name)
    except OSError as exc:
        if exc.errno not in (errno.EPERM, errno.ENOSYS, errno.EOPNOTSUPP, errno.EXDEV):
            raise
    # Some external volumes have no hard links.
    with temp.open("rb") as source, dst.open("xb") as output:
        try:
            shutil.copyfileobj(source, output, 1024 * 1024)
            output.flush()
        except Exception:
            with contextlib.suppress(OSError):
                if os.path.samestat(os.fstat(output.fileno()), dst.lstat()):
                    dst.unlink()
            raise


class Engine:
    def __init__(self, bridge, emit, stopped, answer):
        self.core, self.emit, self.stopped, self.answer = bridge, emit, stopped, answer
        self.active = self.serial = 0
        self.remote_win = self.remote_mac = False
        self.prefix = ""

    def check(self):
        if self.stopped():
            raise Cancelled()

    def event(self, login=False):
        self.check()
        raw = self.core.poll()
        if raw is None:
            return {}
        if raw == "close":
            reject(DISCONNECTED)
        event = json.loads(raw)
        name = event.get("name")
        if name == "permission" and str(event.get("file")).lower() == "false":
            reject(DENIED)
        if name == "set_multiple_windows_session":
            reject("지원하지 않는 세션입니다.")
        if name == "override_file_confirm":
            reject("같은 이름이 있습니다. 다른 폴더를 선택하세요.")
        if name == "job_error":
            if event.get("err") == "one-way-file-transfer-tip":
                reject(DENIED)
            reject(FAILED if self.active else FOLDER)
        if not login and name == "msgbox":
            reject(DISCONNECTED)
        return event

    def connect(self, label):
        peer, host = split_label(label)
        self.emit("status", tr("세션 연결 중…"))
        self.check()
        self.core.open(peer)
        authenticated = False
        pending = ""
        limit = time.monotonic() + 40
        while time.monotonic() < limit:
            self.check()
            if pending:
                secret = self.answer()
                if secret:
                    self.core.login(secret, pending == "2fa")
                    del secret
                    self.emit("auth", "")
                    self.emit("status", tr("세션 연결 중…"))
                    pending = ""
                    limit = time.monotonic() + 90
            e = self.event(login=True)
            kind = e.get("name")
            if kind == "msgbox":
                prompt = e.get("type", "")
                if prompt in ("input-password", "re-input-password", "input-2fa"):
                    pending = "2fa" if prompt == "input-2fa" else "password"
                    self.emit("status", tr("다시 시도하세요." if prompt == "re-input-password"
                                           else "인증 코드" if pending == "2fa" else "비밀번호"))
                    self.emit("auth", pending)
                elif prompt.startswith("wait-remote-accept"):
                    self.emit("status", tr("원격 승인을 기다리는 중…"))
                else:
                    reject(DISCONNECTED)
                limit = time.monotonic() + 180
            elif kind == "peer_info":
                if host and host.casefold() != e.get("hostname", "").casefold():
                    reject("원격 기기가 일치하지 않습니다.")
                platform = e.get("platform", "").lower()
                self.remote_win = platform == "windows"
                self.remote_mac = platform.startswith("mac")
                authenticated = True
                if pending:
                    self.emit("auth", "")
                    pending = ""
                limit = time.monotonic() + 40
            elif kind == "file_dir" and authenticated:
                # Discard the unsolicited initial home directory response.
                return
        reject(TIMEOUT)

    def listing(self, path):
        self.check()
        self.core.listing(str(path))
        limit = time.monotonic() + 45
        while time.monotonic() < limit:
            e = self.event()
            if e.get("name") != "file_dir":
                continue
            d = json.loads(e["value"])
            if int(d["id"]) > 0:
                continue
            remote = PureWindowsPath if self.remote_win else PurePosixPath
            if remote(d["path"]) == path:
                return [Item(row["name"], int(row["entry_type"]), int(row.get("size", 0)))
                        for row in d["entries"]]
        reject(TIMEOUT)

    def find(self, listing, name):
        # Require exact POSIX names. Use conservative comparisons for uploads
        # to typically case-insensitive volumes.
        fold = self.remote_win or (self.remote_mac and self.upload)
        target = name_key(name, fold)
        found = [i for i in listing if name_key(i.name, fold) == target]
        if len(found) > 1:
            reject("같은 이름의 항목이 여러 개입니다.")
        return found[0] if found else None

    def begin(self):
        self.check()
        self.serial += 1
        self.active = self.serial
        return self.active

    def cancel(self):
        if self.active:
            with contextlib.suppress(Exception):
                self.core.cancel(self.active)
            self.active = 0

    def finish(self, src, item):
        metadata = False
        deadline = time.monotonic() + 120
        while time.monotonic() < deadline:
            e = self.event()
            kind = e.get("name")
            if kind == "file_dir" and not self.upload:
                d = json.loads(e["value"])
                if int(d["id"]) != self.active:
                    continue
                files = d["entries"]
                if (len(files) != 1 or files[0]["name"] != "" or int(files[0]["entry_type"]) != 4
                        or int(files[0]["size"]) != item.size or type(src)(d["path"]) != src):
                    reject(CHANGED)
                metadata = True
                deadline = time.monotonic() + 120
            if kind not in ("job_done", "job_progress") or int(e["id"]) != self.active:
                continue
            if kind == "job_done":
                if not self.upload and not metadata:
                    reject(CHANGED)
                self.active = 0
                return
            if item.size:
                percent = max(0, min(99, int(100 * float(e["finished_size"]) / item.size)))
                self.emit("status", self.prefix + str(percent) + "%  " + item.name)
            deadline = time.monotonic() + 120
        reject(TIMEOUT)

    def download(self, src, dst, item):
        # RustDesk writes .digest and .download sidecars. Use a fresh private
        # directory, validate a single ordinary file, then publish by name.
        with tempfile.TemporaryDirectory(prefix=".quickdrop-", dir=str(dst.parent)) as staging:
            temp = Path(staging) / "payload"
            try:
                self.core.copy(self.begin(), src, temp, True)
                self.finish(src, item)
                self.check()
                data = Item.local(temp)
                if data.kind != 4 or data.size != item.size:
                    reject(CHANGED)
                publish(temp, dst)
            finally:
                self.cancel()

    def send(self, src, dst, item):
        if Item.local(src) != item:
            reject(CHANGED)
        if item.folder:
            self.core.mkdir(self.begin(), str(dst))
        else:
            self.core.copy(self.begin(), src, dst, False)
        self.finish(src, item)
        actual = self.find(self.listing(dst.parent), item.name)
        if actual is None or item.kind != actual.kind or (not item.folder and actual.size != item.size):
            reject(CHANGED)

    def siblings(self, entries):
        win = self.remote_win and self.upload
        insensitive = win or (self.remote_mac if self.upload else sys.platform == "darwin")
        verify_siblings(entries, win, insensitive, self.upload)

    def copy(self, src, parent, item, depth=0):
        self.check()
        if depth > 192:
            reject(FOLDER)
        dst = parent / item.name
        if not self.upload:
            vacant(dst)
        self.emit("status", self.prefix + tr("폴더 확인 중…" if item.folder else "전송 중…") + "  " + item.name)
        if not item.folder:
            if self.upload:
                self.send(src, dst, item)
            else:
                self.download(src, dst, item)
            return
        if self.upload:
            children = []
            for child in src.iterdir():
                self.check()
                children.append(Item.local(child))
        else:
            children = self.listing(src)
        self.siblings(children)
        self.check()
        if self.upload:
            self.send(src, dst, item)
        else:
            dst.mkdir(mode=0o700)
        for child in children:
            self.copy(src / child.name, dst, child, depth + 1)

    def run(self, label, text, upload, folder):
        self.upload = upload
        try:
            sources = parse_many(text, upload)
            destination = parse(folder, not upload, directory=True)
            if not upload:
                if not destination.is_dir() or destination.is_symlink():
                    reject("이 PC에서 폴더를 찾을 수 없습니다.")
                for src in sources:
                    vacant(destination / src.name)
            self.connect(label)
            self.emit("status", tr("폴더 확인 중…"))
            if upload and isinstance(destination, PureWindowsPath) != self.remote_win:
                reject(FOLDER)
            targets = self.listing(destination) if upload else []
            cache, items = {}, []
            for src, must_be_folder in sources.items():
                self.check()
                if upload:
                    item = Item.local(src)
                    if any(self.find(targets, item.name + suffix) for suffix in ("", ".download", ".digest")):
                        reject("이미 있습니다 · {0}", item.name)
                else:
                    if isinstance(src, PureWindowsPath) != self.remote_win:
                        reject(FOLDER)
                    if src.parent not in cache:
                        cache[src.parent] = self.listing(src.parent)
                    item = self.find(cache[src.parent], src.name)
                    if not item:
                        reject("일치하는 파일이 없습니다. 경로와 파일명을 확인하세요.")
                    vacant(destination / item.name)
                if must_be_folder and not item.folder:
                    reject("파일과 폴더 구분을 확인하세요.")
                items.append(item)
            self.siblings(items)
            for index, (src, item) in enumerate(zip(sources, items), 1):
                self.prefix = "" if len(items) == 1 else f"{index}/{len(items)}  "
                self.copy(src, destination, item)
            return tr("{0}개 보내기 완료" if upload else "{0}개 받기 완료", len(items))
        except FileExistsError:
            reject("같은 이름이 있습니다. 다른 폴더를 선택하세요.")
        except OSError:
            reject(FOLDER)
        finally:
            self.cancel()
            self.core.close()
