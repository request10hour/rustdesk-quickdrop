![QuickDrop for RustDesk. Paste the full path. Send or receive.](assets/hero.png)

<p align="center">
  <a href="https://request10hour.github.io/rustdesk-quickdrop/"><strong>QuickDrop for RustDesk</strong></a> &nbsp; · &nbsp;
  <a href="#downloads">Downloads</a> &nbsp; · &nbsp;
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/tag/v2.1.0">Release notes</a> &nbsp; · &nbsp;
  <a href="https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt">SHA-256</a>
</p>

<p align="center">
  <a href="docs/ko.md">한국어</a> · <b>English</b> · <a href="docs/ja.md">日本語</a> · <a href="docs/zh-CN.md">简体中文</a> · <a href="docs/zh-TW.md">繁體中文</a> · <a href="docs/es.md">Español</a> · <a href="docs/fr.md">Français</a> · <a href="docs/de.md">Deutsch</a> · <a href="docs/pt-BR.md">Português</a>
</p>

# QuickDrop · File transfer by path for RustDesk

Already have the full path to a remote file? Paste it into **QuickDrop** and click **Receive**. The filename stays in the path. No need to navigate a second file browser or widen a column to find the right file.

QuickDrop is an independent companion app for [RustDesk](https://github.com/rustdesk/rustdesk). Send multiple files and entire folders from one small window. It opens its own authorized file-transfer connection using the installed RustDesk core. The RustDesk file window stays closed. There are no mouse or keyboard macros.

## Downloads

**QuickDrop 2.1.0** · Choose the operating system and CPU of **the computer running QuickDrop**. The other computer only needs RustDesk and file-transfer permission.

| Platform | x64 · AMD64 | ARM64 · AArch64 | RISC-V 64 |
| :--- | :--- | :--- | :--- |
| Windows | [EXE](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop.exe) · [MSI](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-windows-x64.msi) | [EXE](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-arm64.exe) · [MSI](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-windows-arm64.msi) | — |
| Ubuntu / Debian | [DEB](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-amd64.deb) | [DEB](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-arm64.deb) | [DEB](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-riscv64.deb) |
| Fedora / RPM | [RPM](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-x86_64.rpm) | [RPM](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-aarch64.rpm) | — |
| Arch Linux | [pkg.tar.zst](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux-x86_64.pkg.tar.zst) | — | — |
| Linux portable | [tar.gz](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux.tar.gz) | [tar.gz](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux.tar.gz) | [tar.gz](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-linux.tar.gz) |
| macOS preview | [Intel ZIP](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-macos.zip) | [Apple Silicon ZIP](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/QuickDrop-macos.zip) | — |

> [!IMPORTANT]
> Install the matching official [RustDesk 1.5.5 desktop build](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5) separately. QuickDrop checks the local library’s SHA-256 and rejects unrecognized builds, including other releases with the same version label. See [verified builds and test coverage](docs/compatibility.md). Packages are unsigned. Check [SHA256SUMS.txt](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt) before running.

- **Windows** · Open the portable EXE or use the per-user MSI. Requires .NET Framework 4.8 on x64 or 4.8.1 on ARM64. Choose a matching RustDesk installation and open a session.
- **Linux** · Use the native package, then launch **QuickDrop for RustDesk** or run `quickdrop`. The tarball works across the listed Linux architectures. Extract it and run `./QuickDrop/quickdrop`. Requires Python 3.9+ with Tk 8.6+ and the official system-installed RustDesk library.
- **macOS preview** · The same ZIP works with native Intel or Apple Silicon Python. Install [Python with Tk](https://www.python.org/downloads/macos/) and the matching RustDesk app in Applications. Extract the ZIP. The app is unsigned, unnotarized and untested on a Mac. macOS may block it.

On Ubuntu x64, after downloading the DEB into the current directory, run

```sh
sudo apt install ./QuickDrop-linux-amd64.deb
quickdrop --doctor
quickdrop
```

## Your first transfer

1. Connect in RustDesk. In QuickDrop, select the session with the numeric ID or `ID@hostname`. “Studio PC” in the illustrations is a placeholder. Linux and macOS also accept a numeric ID directly when a window title is unavailable, for example on Wayland.
2. Paste the complete source path. Pick **Receive** for a path on the other computer, **Send** for a path on this one.
3. Confirm the destination the first time. If requested, authenticate or wait for remote approval. Watch progress and cancel in QuickDrop.

| | Source | Destination |
| --- | --- | --- |
| **↓ Receive** | Paste a remote path such as `/home/demo/exports/cover.png`. | Choose a local folder once. Only the final folder name appears, such as **Desktop**. Hover for the full path. Click to change it. |
| **↑ Send** | Paste a local path such as `C:\Work\cover.png` or `/home/demo/cover.png`. Windows also supports Explorer drag and drop. On Linux and macOS, right-click the path field to pick files or a folder. | Click **Send**, enter the full path of an existing remote folder such as `/home/demo/inbox`, then confirm. Right-click **Send** to change the destination. It is remembered per device until exit. |

Drag the white margin to move the panel. The pin keeps it on top. Choose **Language** in the session menu to change languages.

## Multiple files and whole folders

Paste one absolute source path per line. This example downloads two files and a folder in one batch.

```text
/home/demo/exports/cover.png
/home/demo/exports/cover-final.png
/home/demo/exports/review notes/
```

- Folders include hidden items, nested files and empty directories. Check their contents before sending.
- Duplicate paths are skipped. Existing files are protected and folders are never merged. Use a different destination if names collide.
- Links, UNC shares, entire roots and names invalid on the receiving filesystem are unsupported.
- **Ctrl+V** pastes. **Ctrl+Enter** receives when the path field is focused. On macOS, use **⌘** in place of **Ctrl**. **Esc** cancels the batch. Completed items stay in place and partial remote items may remain.

![QuickDrop in Korean, English, Japanese, Simplified Chinese, Traditional Chinese, Spanish, French, German and Brazilian Portuguese](assets/languages.png)

## Compatibility and privacy

QuickDrop reads RustDesk window titles and, on Windows, tab labels to identify an open peer. Aliases alone cannot identify the device. Automatic discovery depends on what your window manager exposes. Linux uses `xprop` on X11. macOS can hide titles. The manual ID option does not grant any additional permissions.

The file connection is separate from the active desktop session. RustDesk may reuse a remembered sign-in or ask for a password, verification code or remote approval. QuickDrop never reads RustDesk’s saved credentials and never saves passwords or verification codes. It remembers the download folder and language locally. RustDesk manages its own settings and logs.

This project is unaffiliated with RustDesk. It uses an [internal Flutter bridge](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs) that can change between builds. No RustDesk binaries are included. See [compatibility, checksums and troubleshooting](docs/compatibility.md) for details.

## Build from source

From a Windows x64 PowerShell prompt with .NET Framework 4.8 run

```powershell
.\build.ps1 -Test
```

For the Linux and macOS packages run

```sh
python3 -m unittest discover -s tests
python3 packaging/build.py
```

This builds the Linux tarball and macOS ZIP in `dist/`. Install [nFPM](https://nfpm.goreleaser.com/) for DEB, RPM and Arch packages. See [build details](docs/compatibility.md#build-options) for MSI and ARM64.

[Report a problem](https://github.com/request10hour/rustdesk-quickdrop/issues/new) with the OS, CPU, QuickDrop and RustDesk versions, direction and steps to reproduce. Remove device IDs, private paths and credentials from examples and screenshots.
