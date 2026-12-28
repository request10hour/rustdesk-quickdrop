"""Build Linux packages and a macOS app from the same isolated Python zipapp."""
import argparse
import gzip
import io
import json
from pathlib import Path
import plistlib
import shutil
import struct
import subprocess
import tarfile
import tempfile
import zipfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
SOURCE = ROOT / "desktop"
ICONS = ROOT / "docs/img"
DIST = ROOT / "dist"
PROJECT = "https://github.com/request10hour/rustdesk-quickdrop"
STAMP = (2026, 12, 28, 0, 0, 0)
MTIME = "%04d-%02d-%02dT%02d:%02d:%02dZ" % STAMP
PROGRAM = "quickdrop.pyz"
INSTALLED = "/usr/share/quickdrop/" + PROGRAM
NAME = "rustdesk-quickdrop"
LAUNCHER = '#!/bin/sh\nexec /usr/bin/python3 -I -B "' + INSTALLED + '" "$@"\n'
PORTABLE = '''#!/bin/sh
base="$(cd "$(dirname "$0")" && pwd -P)" || exit 1
exec /usr/bin/python3 -I -B "$base/quickdrop.pyz" "$@"
'''
NOTES = """QuickDrop for RustDesk

Install RustDesk 1.5.5 from its official desktop packages and Python 3.9+
with Tk 8.6+. The architectures of Python and RustDesk need to match.
This independent companion opens a separate authorized file connection.
Keep both QuickDrop and RustDesk updated. Verify the SHA-256 of your download.
See the installation and compatibility notes at
""" + PROJECT + "\n"


def version():
    import ast
    for node in ast.parse((SOURCE / "quickdrop/__init__.py").read_text("utf8")).body:
        if isinstance(node, ast.Assign) and getattr(node.targets[0], "id", "") == "VERSION":
            return ast.literal_eval(node.value)
    raise ValueError("Missing release version")


def put(archive, path, data, executable=False):
    item = zipfile.ZipInfo(path, STAMP)
    item.create_system = 3
    item.external_attr = (0o100755 if executable else 0o100644) << 16
    item.compress_type = zipfile.ZIP_DEFLATED
    archive.writestr(item, data)


def code(path):
    return path.read_text("utf8").encode("utf8")


def bundle(path):
    with zipfile.ZipFile(path, "w") as archive:
        for module in sorted(SOURCE.rglob("*.py")):
            put(archive, module.relative_to(SOURCE).as_posix(), code(module))
        put(archive, "quickdrop/strings.tsv", code(ROOT / "strings.tsv"))
        put(archive, "quickdrop/quickdrop.png", (ICONS / "icon-256.png").read_bytes())


def icns():
    def block(tag, raw):
        return struct.pack(">4sI", tag, len(raw) + 8) + raw
    kinds = {16: b"icp4", 32: b"icp5", 64: b"icp6", 128: b"ic07", 256: b"ic08"}
    return block(b"icns", b"".join(block(tag, (ICONS / f"icon-{n}.png").read_bytes())
                                    for n, tag in kinds.items()))


def mac(app):
    info = dict(CFBundleDisplayName="QuickDrop", CFBundleName="QuickDrop",
                CFBundleExecutable="QuickDrop", CFBundleIconFile="QuickDrop.icns",
                CFBundleIdentifier="io.github.request10hour.rustdesk-quickdrop",
                CFBundleInfoDictionaryVersion="6.0", CFBundlePackageType="APPL",
                CFBundleShortVersionString=version(), CFBundleVersion=version(),
                NSHighResolutionCapable=True,
                CFBundleLocalizations=["ko", "en", "zh-Hans", "zh-Hant", "ja", "fr", "es", "de", "pt-BR"])
    base = "QuickDrop.app/Contents/"
    with zipfile.ZipFile(DIST / "QuickDrop-macos.zip", "w") as archive:
        put(archive, base + "Info.plist", plistlib.dumps(info))
        put(archive, base + "MacOS/QuickDrop", code(HERE / "macos.sh"), True)
        put(archive, base + "Resources/QuickDrop.icns", icns())
        put(archive, base + "Resources/" + PROGRAM, app.read_bytes())
        put(archive, "Read me.txt", NOTES + "\nOpen QuickDrop.app. Unsigned experimental build.\n")


def portable(app):
    files = {"quickdrop": PORTABLE.encode(), PROGRAM: app.read_bytes(),
             "README.txt": (NOTES + "\nRun ./quickdrop or ./quickdrop --doctor.\n").encode()}
    with gzip.GzipFile(str(DIST / "QuickDrop-linux.tar.gz"), "wb", mtime=0) as stream:
        with tarfile.open(mode="w", fileobj=stream) as archive:
            for name, data in files.items():
                meta = tarfile.TarInfo("QuickDrop/" + name)
                meta.size, meta.mode = len(data), 0o755 if name == "quickdrop" else 0o644
                archive.addfile(meta, io.BytesIO(data))


def linux(app, nfpm):
    release = version()
    launcher = app.parent / "quickdrop"
    launcher.write_bytes(LAUNCHER.encode())

    def file(src, dst, mode=0o644):
        # Keep the tar and mtree timestamps identical even when the source
        # filesystem reports fractional seconds.
        return {"src": src.as_posix(), "dst": dst, "file_info": {"mode": mode, "mtime": MTIME}}
    shared = dict(name=NAME, version=release, release="1", platform="linux", mtime=MTIME,
                  maintainer="QuickDrop contributors <request10hour@users.noreply.github.com>",
                  homepage=PROJECT, section="net", priority="optional",
                  description="Send and receive files by path with RustDesk\n"
                              "Compact, independent file transfer client for the official RustDesk 1.5.5 desktop core.",
                  contents=[file(app, INSTALLED), file(launcher, "/usr/bin/quickdrop", 0o755),
                            file(HERE / "quickdrop.desktop", f"/usr/share/applications/{NAME}.desktop"),
                            file(ICONS / "icon-256.png", f"/usr/share/icons/hicolor/256x256/apps/{NAME}.png")])
    targets = [
        ("deb", "amd64", "amd64.deb"), ("deb", "arm64", "arm64.deb"), ("deb", "riscv64", "riscv64.deb"),
        ("rpm", "amd64", "x86_64.rpm"), ("rpm", "arm64", "aarch64.rpm"),
        ("archlinux", "amd64", "x86_64.pkg.tar.zst"),
    ]
    for packager, arch, suffix in targets:
        config = dict(shared, arch=arch)
        if packager == "deb":
            config.update(depends=["python3 (>= 3.9)", "python3-tk"], recommends=["x11-utils"],
                          suggests=["rustdesk (= 1.5.5)"])
        elif packager == "rpm":
            config.update(depends=["python3 >= 3.9", "python3-tkinter"], recommends=["xprop"])
        else:
            config.update(depends=["python>=3.9", "tk", "xorg-xprop"],
                          archlinux={"packager": shared["maintainer"]})
        cfg = app.parent / "nfpm.yaml"
        cfg.write_text(json.dumps(config), encoding="utf8")
        target = DIST / ("QuickDrop-linux-" + suffix)
        subprocess.run([nfpm, "package", "--config", str(cfg), "--packager", packager, "--target", str(target)],
                       cwd=app.parent, check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--nfpm", default=shutil.which("nfpm"), help="nFPM executable for DEB, RPM and Arch")
    args = parser.parse_args()
    DIST.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        path = Path(tmp).resolve() / PROGRAM
        bundle(path)
        portable(path)
        mac(path)
        print("QuickDrop", version(), "portable and macOS packages created.")
        if args.nfpm:
            linux(path, shutil.which(args.nfpm) or str(Path(args.nfpm).resolve()))
        else:
            print("nFPM not found. Skipping native Linux packages.")
