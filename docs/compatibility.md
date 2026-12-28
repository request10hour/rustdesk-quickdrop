# QuickDrop 2.1.0 · compatibility and verification

[Downloads](https://request10hour.github.io/rustdesk-quickdrop/#downloads) · [RustDesk 1.5.5](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5) · [한국어](ko.md)

QuickDrop is a separate client for sending files through a locally installed RustDesk desktop core. It does not ship RustDesk or open its file-transfer UI. The checks below apply to the computer where you run QuickDrop. The remote peer must permit file transfers and authorize the connection.

## What was tested

| Client | Packages | Checks performed |
| --- | --- | --- |
| Windows x64 | EXE, MSI | Application tests, live transfer with an Ubuntu peer, file and directory comparison. Extracted the MSI and verified that it contains the published EXE. |
| Windows ARM64 | EXE, MSI | Cross-compiled. Verified the executable and MSI architecture, MSI payload and native bridge exports. No Windows on ARM runtime test. |
| Ubuntu 24.04 x64 | DEB, tar.gz | DEB installation, desktop entry, compact UI, authentication, send and receive with the installed client, conflict handling and byte comparisons. Checked the tarball with `--doctor`. |
| Ubuntu ARM64, RISC-V 64 | DEB | Extracted packages, ran Python, Tk and RustDesk under QEMU user emulation. Sent and received files and folders with the packaged engine. |
| Fedora 44 x64, Arch Linux x64 | RPM, pkg.tar.zst | Installed with DNF and pacman in isolated Linux filesystems. Started the panel and tested both transfer directions with the matching official core. |
| Fedora 44 ARM64 | RPM | Emulated ARM64 userspace. Loaded the RPM payload and RustDesk core, opened the panel and verified engine transfers in both directions. |
| macOS Intel, Apple Silicon | ZIP | Inspected the app bundle, launch script and both official native libraries. No Mac runtime test. The preview is unsigned and unnotarized. |

Linux integration tests used a disposable offline VM and an authenticated local RustDesk server. The test harness routed a placeholder ID to loopback only inside the lab. The distributed client uses RustDesk IDs. These tests cover native file transfers, including empty directories, hidden files, Unicode names and zero-byte files. They do not establish compatibility with every desktop, relay, server policy or window manager.

## Verify a download

Release assets are unsigned. Download [SHA256SUMS.txt](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt) with the desired file. Compare the hash with the row for the actual filename.

```powershell
Get-FileHash .\QuickDrop.exe -Algorithm SHA256
```

```sh
sha256sum QuickDrop-linux-amd64.deb
# On macOS
shasum -a 256 QuickDrop-macos.zip
```

## Recognized native libraries

QuickDrop uses a version-specific [internal RustDesk interface](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs). These are SHA-256 values of the **extracted native libraries** from official RustDesk 1.5.5 desktop releases. Use the separate release checksums above for QuickDrop downloads.

| Local system | Library SHA-256 |
| --- | --- |
| Windows x64 · 1.5.5+73 | `0cd52912d9a428044627a2f74cfb8fe7e7d0ba05d48f1296428442f2f4dcf05e` |
| Windows ARM64 | `6b6c169f95ed76f705d307767a2e9ea64146768c6d99d18c62ed45fd04dc70f9` |
| Linux x64 · DEB or RPM | `b943895ef679db538f6f0f16c0f86f641537234ac84389db23e196124611942c` |
| Linux x64 · Arch | `863c8db5fb09e3f132e387e44ea7816d0beb313b9bb07a84ab2d1d7bdcff4170` |
| Linux ARM64 · DEB or RPM | `53c70c2e9f470ac4411cf340097e861f145504d7d1f6fe2024579b7bb623dc5c` |
| Linux RISC-V 64 · DEB | `9eba490ed72bac63bdcb269af5c4f9d681f3a8c85b67d430be16aa47d555dd98` |
| macOS Intel | `b44e845f56d397441b1f8db46c21ddd8cc67ea3273856004b97b5cf6db900692` |
| macOS Apple Silicon | `1345e5faafab6fbd033cd2175965fa5146657f5d9648bcd8c7d2d192a7283245` |

- Windows uses `librustdesk.dll` beside the running RustDesk executable. Match x64 with x64 and ARM64 with ARM64.
- Linux looks for `/usr/share/rustdesk/lib/librustdesk.so`. Flatpak and AppImage layouts are unsupported. For the portable QuickDrop tarball, install Python 3.9+ with Tk 8.6+ and the dependencies of your RustDesk package. On Ubuntu the Tk package is `python3-tk`. On Fedora it is `python3-tkinter`.
- On macOS, install RustDesk in `/Applications` or `~/Applications`. The preview uses `RustDesk.app/Contents/Frameworks/liblibrustdesk.dylib`. Install a native [Python distribution with Tk](https://www.python.org/downloads/macos/). Use a Python process that matches RustDesk’s CPU architecture. The ZIP includes a script launcher and a Python application, with no embedded interpreter. If macOS blocks the app, the source can be reviewed and run with `python3 -I -B desktop`.
- The mobile, web, 32-bit and legacy Sciter clients are unsupported. An unknown local library is rejected before it is loaded. Keep RustDesk updated and use a compatible QuickDrop release. Do not substitute an unverified library.

## Troubleshooting

**No session listed**

On Windows, open a RustDesk session with a numeric ID or `ID@hostname`. An alias alone cannot identify a device. On Linux, X11 discovery uses `xprop`. Native Wayland windows and macOS privacy settings can hide titles. On Linux and macOS choose **Enter device ID** for a manual connection.

**Sign-in is requested again**

The file connection is separately authorized. The RustDesk core may use a remembered login, prompt for a password or code, or wait for approval. QuickDrop does not extract credentials or bypass permissions.

**Check the local installation**

Run `quickdrop --doctor` on packaged Linux installs, `./QuickDrop/quickdrop --doctor` from the extracted tarball, or `./QuickDrop.app/Contents/MacOS/QuickDrop --doctor` on macOS. This checks Python/Tk and the recognized RustDesk library without starting a file transfer.

**An item already exists**

Select another destination. QuickDrop does not merge folders. After cancellation, check the destination before trying again. If a folder contains a link or a name the destination cannot represent, move that item out of the batch.

**Where preferences are stored**

The download folder and selected language are stored under `%LOCALAPPDATA%\QuickDrop` on Windows, `$XDG_CONFIG_HOME/quickdrop` (normally `~/.config/quickdrop`) on Linux and `~/Library/Application Support/QuickDrop` on macOS. Remote folders are remembered for the current run only. RustDesk controls its own settings and logs.

## Build options

The Windows build uses WPF and the .NET Framework. For a portable x64 build, run `.\build.ps1 -Test`. For MSI output pass a WiX 3 binary directory containing `candle.exe` and `light.exe`. For ARM64 use a Roslyn compiler with ARM64 support and .NET Framework 4.8.1 reference assemblies. The release used Roslyn 4.14 and WiX 3.14.1.

```powershell
.\build.ps1 -Test -Arch arm64 -CompilerPath "$Roslyn\csc.exe" -ReferencePath $Net481 -WixBin $WixBin
```

The Unix desktop client uses Python’s standard library, including Tk and ctypes. The same code runs as a source directory or a zip application. nFPM is optional for building distro packages and unnecessary at runtime.

```sh
python3 -m unittest discover -s tests
python3 -I -B desktop --version
python3 packaging/build.py --nfpm /path/to/nfpm
```

Run tests on a Unix system to include filesystem-specific cases. Native bindings live in [Bridge.cs](../Bridge.cs) and [bridge.py](../desktop/quickdrop/bridge.py). A new RustDesk release needs a review of the bridge signatures, native library digests and real transfers on the target platforms.
