"""Exercise both portable launchers and inspect the shipped zipapp."""
import importlib.util
from pathlib import Path
import plistlib
import stat
import subprocess
import sys
import tarfile
import tempfile
import unittest
import zipfile
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location("package_build", ROOT / "packaging/build.py")
build = importlib.util.module_from_spec(spec)
spec.loader.exec_module(build)


class ArchiveTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        dist = patch.object(build, "DIST", self.root)
        dist.start()
        self.addCleanup(dist.stop)
        self.app = self.root / "quickdrop.pyz"
        build.bundle(self.app)

    def test_zipapp(self):
        output = subprocess.check_output([sys.executable, "-I", "-B", str(self.app), "--version"])
        self.assertEqual(output.decode().strip(), "QuickDrop " + build.version())
        with zipfile.ZipFile(self.app) as z:
            self.assertIsNone(z.testzip())
            self.assertIn("quickdrop/strings.tsv", z.namelist())
            self.assertIn("quickdrop/quickdrop.png", z.namelist())
            self.assertIn("quickdrop/bridge.py", z.namelist())
            self.assertTrue(all(name.endswith((".py", ".png", ".tsv")) for name in z.namelist()))
            self.assertNotIn(b"\r", z.read("quickdrop/strings.tsv"))

    def test_macos_app(self):
        build.mac(self.app)
        with zipfile.ZipFile(self.root / "QuickDrop-macos.zip") as z:
            prefix = "QuickDrop.app/Contents/"
            meta = plistlib.loads(z.read(prefix + "Info.plist"))
            self.assertEqual(meta["CFBundleVersion"], build.version())
            self.assertEqual(len(meta["CFBundleLocalizations"]), 9)
            executable = prefix + "MacOS/" + meta["CFBundleExecutable"]
            self.assertTrue(z.getinfo(executable).external_attr >> 16 & stat.S_IXUSR)
            self.assertTrue(z.read(executable).startswith(b"#!/bin/sh\n"))
            self.assertNotIn(b"\r", z.read(executable))
            icon = z.read(prefix + "Resources/" + meta["CFBundleIconFile"])
            self.assertEqual(icon[:4], b"icns")
            self.assertEqual(int.from_bytes(icon[4:8], "big"), len(icon))
            self.assertEqual(z.read(prefix + "Resources/quickdrop.pyz"), self.app.read_bytes())

    def test_linux_portable(self):
        build.portable(self.app)
        with tarfile.open(self.root / "QuickDrop-linux.tar.gz") as t:
            script = t.getmember("QuickDrop/quickdrop")
            self.assertEqual(script.mode, 0o755)
            data = t.extractfile(script).read()
            self.assertTrue(data.startswith(b"#!/bin/sh\n"))
            self.assertNotIn(b"\r", data)
            self.assertEqual(t.extractfile("QuickDrop/quickdrop.pyz").read(), self.app.read_bytes())


if __name__ == "__main__":
    unittest.main()
