"""Narrow RustDesk 1.5.5 flutter_rust_bridge 1.80.1 adapter, worker process only."""
import ctypes as c
import hashlib
import os
import platform
import queue
import socket
import sys
import time
import uuid
from pathlib import Path

from . import reject

# These are hashes of the extracted libraries, NOT of the installers.
# Reject all other releases before invoking any internal ABI.
CORES = {
    ("Linux", "x86_64"): {
        "b943895ef679db538f6f0f16c0f86f641537234ac84389db23e196124611942c",  # deb, rpm
        "863c8db5fb09e3f132e387e44ea7816d0beb313b9bb07a84ab2d1d7bdcff4170",  # Arch
    },
    ("Linux", "aarch64"): {"53c70c2e9f470ac4411cf340097e861f145504d7d1f6fe2024579b7bb623dc5c"},
    ("Linux", "riscv64"): {"9eba490ed72bac63bdcb269af5c4f9d681f3a8c85b67d430be16aa47d555dd98"},
    ("Darwin", "arm64"): {"1345e5faafab6fbd033cd2175965fa5146657f5d9648bcd8c7d2d192a7283245"},
    ("Darwin", "x86_64"): {"b44e845f56d397441b1f8db46c21ddd8cc67ea3273856004b97b5cf6db900692"},
}

P, B, N, L = c.c_void_p, c.c_uint8, c.c_int32, c.c_int64
Post = c.CFUNCTYPE(B, L, P)
STREAM, COMMAND, CLOSE = 10, 11, 12


def library():
    system, machine = platform.system(), platform.machine()
    permitted = CORES.get((system, machine), set())
    if system == "Darwin":
        candidates = [d / "RustDesk.app/Contents/Frameworks/liblibrustdesk.dylib"
                      for d in (Path("/Applications"), Path.home() / "Applications")]
    else:
        candidates = [Path("/usr/share/rustdesk/lib/librustdesk.so")]
    if permitted and c.sizeof(P) == 8 and sys.byteorder == "little":
        for path in candidates:
            try:
                with path.open("rb") as f:
                    digest = hashlib.sha256()
                    for chunk in iter(lambda: f.read(1024 * 1024), b""):
                        digest.update(chunk)
                    if digest.hexdigest() not in permitted:
                        continue
                    # On Linux load the same open file we just validated.
                    location = "/proc/self/fd/%d" % f.fileno() if system == "Linux" else str(path)
                    return c.CDLL(location, mode=c.RTLD_LOCAL)
            except OSError:
                continue
    reject("RustDesk 1.5.5 {0} 필요", machine)


def read_object(p, depth=0):
    """Copy a Dart_CObject before the native callback returns."""
    if not p or depth > 8:
        raise ValueError()
    tag = N.from_address(p).value
    if tag == 0:
        return None
    if tag in (1, 2, 3, 4):
        return (None, B, N, L, c.c_double)[tag].from_address(p + 8).value
    if tag == 5:
        return c.string_at(P.from_address(p + 8).value).decode("utf-8")
    if tag == 6:
        length = L.from_address(p + 8).value
        if not 0 <= length <= 64:
            raise ValueError()
        ptrs = P.from_address(p + 16).value
        return [read_object(P.from_address(ptrs + 8 * i).value, depth + 1) for i in range(length)]
    raise ValueError("Unsupported Dart type")


class Bridge:
    def __init__(self):
        self.events = queue.Queue()
        self.sid = uuid.uuid4().bytes
        self.opened = False
        self.lib = library()
        self.setup()

    def setup(self):
        def bind(name, out, *args):
            fn = getattr(self.lib, name)
            fn.restype = out
            fn.argtypes = args
            return fn

        self.allocate = bind("new_uint_8_list_0", P, N)
        self.free = bind("free_WireSyncReturn", None, P)
        self.add = bind("wire_session_add_sync", P, P, P, B, B, B, B, B, P, B, P, B, P, P)
        self.start = bind("wire_session_start", None, L, P, P)
        self.read_dir = bind("wire_session_read_remote_dir", None, L, P, P, B)
        self.send = bind("wire_session_send_files", None, L, P, N, P, P, N, B, B, B)
        self.create_dir = bind("wire_session_create_dir", None, L, P, N, P, B)
        self.password = bind("wire_session_login", None, L, P, P, P, P, B)
        self.twofa = bind("wire_session_send2fa", None, L, P, P, B)
        self.cancel_job = bind("wire_session_cancel_job", None, L, P, N)
        self.shutdown = bind("wire_session_close", None, L, P)
        self.callback = Post(self._post)
        bind("store_dart_post_cobject", None, Post)(self.callback)
        bind("wire_main_get_version", None, L)(1)
        self.version = self._result(1)
        if self.version != "1.5.5":
            reject("RustDesk 1.5.5 {0} 필요", platform.machine())
        for port, name in ((2, "id"), (3, "name")):
            bind("wire_main_device_" + name, None, L, P)(port, self.wire(socket.gethostname()))
            self._result(port)
        bind("wire_main_init", None, L, P, P)(4, self.wire(str(Path.home() / "Documents")), self.wire(""))
        self._result(4)

    def wire(self, value):
        # Rust takes ownership of each newly allocated list, even empty values.
        raw = value if isinstance(value, bytes) else value.encode("utf-8")
        ptr = self.allocate(len(raw))
        if raw:
            c.memmove(P.from_address(ptr).value, raw, len(raw))
        return ptr

    def _post(self, port, data):
        try:
            body = read_object(data)
            if port != COMMAND or body[0] != 0:
                self.events.put((port, body))
            return 1
        except Exception:
            self.events.put((port, [1]))
            return 0

    def _result(self, expected):
        try:
            port, body = self.events.get(timeout=12)
        except queue.Empty:
            reject("연결 시간이 초과되었습니다.")
        if port != expected or len(body) < 2 or body[0] != 0:
            reject("지원하지 않는 세션입니다.")
        return body[1]

    def open(self, peer):
        w = self.wire
        result = self.add(w(self.sid), w(peer), 1, 0, 0, 0, 0, w(""), 0, w(""), 0, None, w(""))
        if not result:
            reject("지원하지 않는 세션입니다.")
        try:
            if read_object(result) != ["", 1]:
                reject("지원하지 않는 세션입니다.")
        finally:
            self.free(result)
        self.opened = True
        self.start(STREAM, w(self.sid), w(peer))

    def poll(self):
        try:
            port, body = self.events.get(timeout=0.10)
        except queue.Empty:
            return None
        if port != STREAM or len(body) < 2 or body[0] != 0:
            reject("연결이 끊어졌습니다.")
        ev = body[1]
        if isinstance(ev, list) and len(ev) > 1 and ev[0] == 0:
            return ev[1]
        return None

    def login(self, text, two_factor):
        w = self.wire
        if two_factor:
            self.twofa(COMMAND, w(self.sid), w(text), 0)
        else:
            self.password(COMMAND, w(self.sid), w(""), w(""), w(text), 0)

    def listing(self, path):
        self.read_dir(COMMAND, self.wire(self.sid), self.wire(path), 1)

    def mkdir(self, job, path):
        self.create_dir(COMMAND, self.wire(self.sid), job, self.wire(path), 1)

    def copy(self, job, src, dst, download):
        self.send(COMMAND, self.wire(self.sid), job, self.wire(str(src)), self.wire(str(dst)), 0, 1, int(download), 0)

    def cancel(self, job):
        self.cancel_job(COMMAND, self.wire(self.sid), job)

    def close(self):
        if self.opened:
            self.opened = False
            self.shutdown(CLOSE, self.wire(self.sid))
            deadline = time.monotonic() + 1.5
            while time.monotonic() < deadline:
                try:
                    if self.events.get(timeout=0.1)[0] == CLOSE:
                        break
                except queue.Empty:
                    pass
