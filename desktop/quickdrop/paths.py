"""Path handling. Remote paths are lexical, never opened by the local OS."""
import os
import re
import stat
import unicodedata
from dataclasses import dataclass
from pathlib import Path, PurePosixPath, PureWindowsPath
from . import reject

DRIVE = re.compile(r"[a-zA-Z]:[/\\]")
RESERVED = re.compile(r"(?:CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[0-9¹²³])", re.I)


def name_key(text, insensitive):
    return unicodedata.normalize("NFC", text).casefold() if insensitive else text


def component(name, windows=False):
    if not name or name in (".", "..") or "/" in name or "\\" in name:
        reject(". 또는 .. 없이 전체 경로를 입력하세요.")
    if any(ord(x) < 32 or x in "\x7f\u2028\u2029" for x in name):
        reject("한 줄에 경로 하나만 입력하세요.")
    if windows:
        if re.search(r'[<>:"|?*]', name) or name.endswith((" ", ".")):
            reject("Windows에서 사용할 수 없는 이름입니다.")
        if RESERVED.fullmatch(name.partition(".")[0].rstrip(" ")):
            reject("Windows 예약 이름은 사용할 수 없습니다.")
    return name


def unquote(text):
    if not text.strip():
        reject("경로를 입력하세요.")
    text = text.lstrip(" ")
    if text[:1] in ('"', "'"):
        text = text.rstrip(" ")
        if len(text) < 3 or text[-1] != text[0]:
            reject("경로의 따옴표를 확인하세요.")
        text = text[1:-1]
    return text


def parse(text, local, directory=False):
    text = unquote(text)
    if text.startswith(("//", "\\\\")):
        reject("네트워크 공유 경로는 지원하지 않습니다.")
    win = bool(DRIVE.match(text))
    if local and not text.startswith("/"):
        reject("이 PC의 전체 경로를 입력하세요.")
    if win:
        text = text.replace("\\", "/")
    elif not text.startswith("/"):
        reject("드라이브 또는 /로 시작하는 전체 경로를 입력하세요.")
    parts = text[3 if win else 1:].split("/")
    for part in filter(None, parts):
        component(part, win)
    path = (PureWindowsPath if win else Path if local else PurePosixPath)(text)
    if not path.name and not directory:
        reject("루트 폴더는 전송할 수 없습니다.")
    return path


def parse_many(text, upload):
    sources = {}
    for line in text.replace("\r", "\n").split("\n"):
        if not line.strip():
            continue
        path = parse(line, upload)
        folder = unquote(line).endswith(("/", "\\"))
        sources[path] = folder or sources.get(path, False)
    if not sources:
        reject("경로를 입력하세요.")
    return sources


@dataclass(frozen=True)
class Item:
    name: str
    kind: int
    size: int

    def validate(self, windows=False):
        component(self.name, windows)
        if self.kind not in (0, 4):
            reject("링크는 전송할 수 없습니다.")
        if self.size < 0:
            reject("파일이 변경되었습니다. 다시 확인하세요.")

    @property
    def folder(self):
        return self.kind == 0

    @classmethod
    def local(cls, path):
        try:
            st = path.lstat()
        except FileNotFoundError:
            reject("이 PC에서 파일이나 폴더를 찾을 수 없습니다.")
        if stat.S_ISDIR(st.st_mode):
            return cls(path.name, 0, 0)
        if stat.S_ISREG(st.st_mode):
            return cls(path.name, 4, st.st_size)
        reject("링크는 전송할 수 없습니다.")


def vacant(path):
    if os.path.lexists(path):
        reject("이미 있습니다 · {0}", path.name)


def verify_siblings(entries, windows, insensitive, upload):
    seen = set()
    for item in entries:
        item.validate(windows)
        key = name_key(item.name, insensitive)
        if key in seen:
            reject("같은 이름은 따로 전송하세요. {0}", item.name)
        seen.add(key)
    if upload:
        for name in seen:
            if name + ".digest" in seen or name + ".download" in seen:
                reject("같은 이름은 따로 전송하세요.")
