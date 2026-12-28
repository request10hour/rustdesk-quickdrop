"""Read-only RustDesk session discovery. No UI input or credential access."""
import ctypes as c
import os
import plistlib
import re
import subprocess
import sys
import time
from pathlib import Path
from . import reject

LABEL = re.compile(r"([0-9]{5,16}|[0-9]{1,3}(?:[ \u00a0\u202f][0-9]{3}){1,5})(?:@([^@\s/\\]+))?")
SUFFIXES = (" - Remote Desktop - RustDesk", " - File Transfer - RustDesk", " - RustDesk")


def split_label(text):
    match = LABEL.fullmatch(text.strip())
    if not match:
        reject("지원하지 않는 세션입니다.")
    digits = "".join(match[1].split())
    if not 5 <= len(digits) <= 16:
        reject("지원하지 않는 세션입니다.")
    return digits, match[2] or ""


def title_label(title):
    for suffix in SUFFIXES:
        if title.endswith(suffix):
            title = title[:-len(suffix)].strip()
            break
    if LABEL.fullmatch(title):
        return title
    return ""


def linux_titles():
    # xprop is optional. Reading PID first prevents collecting other window titles.
    if not os.getenv("DISPLAY") or not Path("/usr/bin/xprop").exists():
        return
    deadline = time.monotonic() + 3.0

    def prop(*args):
        left = deadline - time.monotonic()
        if left <= 0:
            raise TimeoutError()
        return subprocess.run(["/usr/bin/xprop", *args], timeout=min(left, 1),
                              capture_output=True, env=dict(os.environ, LC_ALL="C.UTF-8")).stdout.decode("utf8", "replace")

    windows = re.findall(r"0x[0-9a-fA-F]+", prop("-root", "_NET_CLIENT_LIST"))
    for window in windows[:160]:
        m = re.search(r"=\s*(\d+)\s*$", prop("-id", window, "_NET_WM_PID"))
        if not m:
            continue
        proc = Path("/proc") / m[1]
        try:
            if proc.stat().st_uid != os.getuid() or Path(os.readlink(proc / "exe")).name.lower() != "rustdesk":
                continue
        except OSError:
            continue
        text = prop("-id", window, "_NET_WM_NAME", "WM_NAME")
        names = re.findall(r'=\s*"([^"\n]+)"', text)
        if names:
            yield names[0]


def mac_titles():
    # On recent macOS releases titles may be unavailable. Do not request
    # screen-recording or accessibility permissions. Manual IDs work too.
    cg = c.CDLL("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")
    cf = c.CDLL("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")
    p = c.c_void_p
    cg.CGWindowListCopyWindowInfo.argtypes = [c.c_uint32, c.c_uint32]
    cg.CGWindowListCopyWindowInfo.restype = p
    cf.CFPropertyListCreateData.argtypes = [p, p, c.c_long, c.c_ulong, p]
    cf.CFPropertyListCreateData.restype = p
    cf.CFDataGetBytePtr.argtypes = [p]
    cf.CFDataGetBytePtr.restype = p
    cf.CFDataGetLength.argtypes = [p]
    cf.CFDataGetLength.restype = c.c_long
    cf.CFRelease.argtypes = [p]
    cf.CFRelease.restype = None
    info = cg.CGWindowListCopyWindowInfo(17, 0)
    if not info:
        return
    try:
        data = cf.CFPropertyListCreateData(None, info, 200, 0, None)
        if not data:
            return
        try:
            windows = plistlib.loads(c.string_at(cf.CFDataGetBytePtr(data), cf.CFDataGetLength(data)))
        finally:
            cf.CFRelease(data)
    finally:
        cf.CFRelease(info)
    for window in windows:
        if window.get("kCGWindowOwnerName", "").lower() == "rustdesk":
            yield window.get("kCGWindowName") or ""


def discover():
    labels = []
    try:
        iterator = mac_titles() if sys.platform == "darwin" else linux_titles()
        for title in iterator:
            label = title_label(title)
            if label and label not in labels:
                labels.append(label)
    except (OSError, ValueError, AttributeError, subprocess.SubprocessError, plistlib.InvalidFileException):
        pass
    return labels
