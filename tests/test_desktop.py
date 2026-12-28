"""Offline tests. These never start RustDesk or connect to a real device."""
import ast
import ctypes as c
import errno
import json
import os
from pathlib import Path, PurePosixPath, PureWindowsPath
import queue
import sys
import tempfile
import unittest
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "desktop"))
from quickdrop import Cancelled, LANGUAGES, Problem, detect, tr, translate
from quickdrop.bridge import read_object
from quickdrop.engine import Engine, publish
from quickdrop.paths import parse, parse_many, component, Item, verify_siblings
from quickdrop.peers import split_label, title_label
from quickdrop.worker import encode


class InputTests(unittest.TestCase):
    def test_multiple(self):
        paths = parse_many('"/home/demo/space file.png"\r\n/home/demo/폴더\n/home/demo/폴더/\n\n', False)
        self.assertEqual(paths, {PurePosixPath("/home/demo/space file.png"): False,
                                 PurePosixPath("/home/demo/폴더"): True})
        self.assertEqual(str(parse("C:/Work/안녕.txt", False)), "C:\\Work\\안녕.txt")
        self.assertEqual(parse("'/tmp/log file'", False).name, "log file")
        self.assertEqual(str(parse("/", False, True)), "/")
        self.assertEqual(str(parse("D:\\", False, True)), "D:\\")
        self.assertEqual(parse("/home/demo/a ", False).name, "a ")

    def test_rejections(self):
        for raw in ("", " ", ".", "x", "/", "//share/file", "\\\\server\\folder", "C:/", "Z:abc",
                    "'/open", "/../x", "/x/./y", "/path\\folder", "/a\tb", "/name\x00", "/name\n/a",
                    "C:/folder/nul.txt", "C:/foo:bar", "C:/what?", "C:/end.", "C:/end ",
                    "C:/COM¹.log", "C:/COM1 .out", "C:/AUX", "/file\u2028name"):
            with self.subTest(path=raw), self.assertRaises(Problem):
                parse(raw, False)
        with self.assertRaises(Problem):
            parse_many("  \r\n  ", False)
        with self.assertRaises(Problem):
            parse("D:/file", True)
        for name in ("", "..", "x/y", "\\", "a\rb"):
            with self.subTest(name=name), self.assertRaises(Problem):
                component(name)

    def test_names(self):
        names = [Item("A", 4, 1), Item("a", 4, 1)]
        verify_siblings(names, False, False, True)
        with self.assertRaises(Problem):
            verify_siblings(names, False, True, False)
        for pair in (("é", "e\u0301"), ("a", "a.download"), ("A", "a.digest")):
            with self.subTest(pair=pair), self.assertRaises(Problem):
                verify_siblings([Item(n, 4, 0) for n in pair], True, True, True)
        for kind, size in ((1, 2), (2, 0), (4, -1), (5, 1)):
            with self.assertRaises(Problem):
                Item("entry", kind, size).validate()

    def test_peer(self):
        self.assertEqual(("123456789", "studio"), split_label("123 456\u202f789@studio"))
        for title in ("123456789@studio - Remote Desktop - RustDesk",
                      "123456789@studio - File Transfer - RustDesk", "123456789@studio - RustDesk"):
            self.assertEqual(title_label(title), "123456789@studio")
        for label in ("123", "local", "192.0.2.1", "alias 123456", "123456@one@two", "12 345 67",
                      "123456#server", "x123456", "123456@a/b", "12345678912345678"):
            with self.subTest(label=label), self.assertRaises(Problem):
                split_label(label)

    def test_language_catalog(self):
        rows = [line.split("\t") for line in (ROOT / "strings.tsv").read_text("utf-8-sig").splitlines()]
        self.assertEqual(rows[0], list(LANGUAGES))
        self.assertEqual(len({row[0] for row in rows}), len(rows))
        for row in rows:
            self.assertEqual(len(row), 9)
            self.assertTrue(all(value.strip() for value in row))
        literal_keys = set()
        for module in (ROOT / "desktop/quickdrop").glob("*.py"):
            tree = ast.parse(module.read_text("utf8"))
            for fn in ast.walk(tree):
                if isinstance(fn, ast.Call) and getattr(fn.func, "id", "") in ("tr", "reject"):
                    if isinstance(fn.args[0], ast.Constant):
                        literal_keys.add(fn.args[0].value)
        for i, lang in enumerate(LANGUAGES):
            translate(lang)
            for key in literal_keys:
                self.assertTrue(tr(key, 2))
            for row in rows[1:]:
                self.assertEqual(tr(row[0], 17), row[i].format(17))
                self.assertEqual("{0}" in row[0], "{0}" in row[i])
        translate("en")
        for source, dest in [("ja_JP", "ja"), ("zh_Hant", "zh-TW"), ("zh_CN.utf8", "zh-CN"),
                             ("pt", "pt-BR"), ("ko_KR", "ko"), ("it_IT", "en")]:
            self.assertEqual(detect(source), dest)

    def test_messages(self):
        raw = encode({"text": "/tmp/아침\n/tmp/下午"})
        self.assertTrue(raw.isascii())
        self.assertEqual(raw.count(b"\n"), 1)
        self.assertEqual(json.loads(raw)["text"], "/tmp/아침\n/tmp/下午")
        value = c.create_string_buffer("한글".encode("utf8"))
        wire = (c.c_int64 * 3)(5, c.addressof(value), 0)
        self.assertEqual(read_object(c.addressof(wire)), "한글")
        for bad in ((6, 999, 0), (999, 0, 0)):
            wire = (c.c_int64 * 3)(*bad)
            with self.assertRaises(ValueError):
                read_object(c.addressof(wire))


class Stub:
    def __init__(self):
        self.mail = queue.SimpleQueue()
        self.closed = self.opened = False
        self.cancelled = []
        self.sent = []
        self.prompt = False
        self.conflict = False
        self.corrupt = False

    def push(self, name, **kw):
        self.mail.put(json.dumps(dict(name=name, **kw)))

    def result(self, **data):
        self.push("file_dir", value=json.dumps(data))

    def open(self, peer):
        self.opened = True
        if self.prompt:
            self.push("msgbox", type="input-password")
        else:
            self.ready()

    def login(self, text, second):
        self.sent.append((text, second))
        if second:
            self.ready()
        else:
            self.push("msgbox", type="input-2fa")

    def ready(self):
        self.push("peer_info", hostname="studio", platform="Linux")
        self.result(id=-1, path="/", entries=[])

    def poll(self):
        return self.mail.get_nowait()

    def close(self):
        self.closed = True

    def cancel(self, n):
        self.cancelled.append(n)

    def listing(self, folder):
        entries = []
        for f in Path(folder).iterdir():
            entries.append(dict(name=f.name, size=f.stat().st_size,
                                entry_type=2 if f.is_symlink() else 0 if f.is_dir() else 4))
        self.result(id=0, path=folder, entries=entries)

    def mkdir(self, n, path):
        Path(path).mkdir()
        self.push("job_done", id=n)

    def copy(self, n, src, dst, download):
        data = Path(src).read_bytes()
        if self.conflict:
            self.push("override_file_confirm")
            return
        if download:
            self.result(id=n, path=str(src), entries=[dict(name="", entry_type=4, size=len(data))])
        Path(dst).write_bytes(data + (b"!" if self.corrupt else b""))
        self.push("job_progress", id=n, finished_size=len(data))
        self.push("job_done", id=n)


@unittest.skipUnless(os.name == "posix", "Unix filesystem semantics")
class TransferTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.home = Path(self.temp.name).resolve()
        self.src = self.home / "local"
        self.dst = self.home / "remote"
        self.out = self.home / "out"
        for path in (self.src, self.dst, self.out):
            path.mkdir()
        self.empty = self.src / "blank.txt"
        self.empty.touch()
        self.folder = self.src / "test 폴더"
        self.folder.mkdir()
        (self.folder / "empty dir").mkdir()
        (self.folder / ".hidden").write_bytes(b"content")
        self.core = Stub()
        self.answer = iter(["a", "b"])
        self.signals = []
        self.client = Engine(self.core, lambda *a: self.signals.append(a), lambda: False,
                             lambda: next(self.answer))
        self.peer = "123456789@studio"

    def test_roundtrip(self):
        self.core.prompt = True
        self.client.run(self.peer, f"{self.empty}\n{self.folder}/", True, str(self.dst))
        self.assertTrue(self.core.closed)
        self.assertEqual(self.core.sent, [("a", False), ("b", True)])
        self.core.prompt = False
        self.client.run(self.peer, f"{self.dst / self.empty.name}\n{self.dst / self.folder.name}",
                        False, str(self.out))
        self.assertTrue((self.out / self.folder.name / "empty dir").is_dir())
        self.assertEqual((self.out / self.folder.name / ".hidden").read_bytes(), b"content")
        self.assertEqual((self.out / self.empty.name).read_bytes(), b"")
        self.assertEqual(len(list(self.out.rglob("*"))), 4)

    def test_local_conflict(self):
        local = self.dst / self.empty.name
        local.write_bytes(b"keep")
        for upload in (False, True):
            with self.assertRaises(Problem):
                self.client.run(self.peer, str(self.empty), upload, str(self.dst))
            self.assertEqual(local.read_bytes(), b"keep")

    def test_authentication_and_permission(self):
        with self.assertRaises(Problem):
            self.client.run("123456789@different", str(self.empty), True, str(self.dst))
        self.core = Stub()
        self.core.push("permission", file=False)
        self.client.core = self.core
        with self.assertRaises(Problem):
            self.client.run(self.peer, str(self.empty), True, str(self.dst))
        self.assertTrue(self.core.closed)

    def test_conflict_and_cancellation(self):
        self.core.conflict = True
        with self.assertRaises(Problem):
            self.client.run(self.peer, str(self.empty), False, str(self.out))
        self.assertEqual(self.core.cancelled, [1])
        self.assertFalse(list(self.out.iterdir()))
        self.client.stopped = lambda: True
        with self.assertRaises(Cancelled):
            self.client.run(self.peer, str(self.empty), True, str(self.dst))
        self.assertFalse(list(self.dst.iterdir()))

    def test_local_and_remote_symlinks(self):
        link = self.src / "link"
        link.symlink_to(self.empty)
        for upload in (True, False):
            with self.assertRaises(Problem):
                self.client.run(self.peer, str(link), upload, str(self.out))
            self.assertFalse(list(self.out.iterdir()))

    def test_final_size(self):
        self.core.corrupt = True
        with self.assertRaises(Problem):
            self.client.run(self.peer, str(self.empty), False, str(self.out))
        self.assertFalse(list(self.out.iterdir()))

    def test_exclusive_publish(self):
        target = self.out / self.empty.name
        with patch("os.link", side_effect=OSError(errno.EPERM, "unsupported")):
            publish(self.empty, target)
            with self.assertRaises(FileExistsError):
                publish(self.empty, target)
        with self.assertRaises(Problem):
            publish(self.empty, target)
        self.assertEqual(target.read_bytes(), b"")


if __name__ == "__main__":
    unittest.main()
